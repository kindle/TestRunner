//-------------------------------------------------------------------------------------------------
// <copyright file="ClientMonitor.xaml.cs" company="Microsoft" author="Bailin Wei">
//     Copyright (c) Microsoft Corporation. All rights reserved.
// </copyright>
//-------------------------------------------------------------------------------------------------

using System.Drawing;
using System.Windows;
using System.Windows.Media;

namespace TestRunner.Views
{
    using System;
    using System.Collections.Generic;
    using System.Threading.Tasks;
    using System.Windows.Controls;
    using System.Windows.Forms.Integration;
    
    using MSTSCLib;
    using TestRunner.Models;
    using TestRunner.ViewModels;

    /// <summary>
    /// Interaction logic for ClientMonitor.xaml
    /// </summary>
    public partial class ClientMonitor : UserControl
    {
        private const int PreferredRdpPort = 5616;
        private const int DefaultRdpPort = 3389;

        private readonly Dictionary<string, StackPanel> HostList = new Dictionary<string, StackPanel>();

        public ClientMonitor()
        {
            InitializeComponent();
        }

        public void RemoteMachineByName(TestMachine machine)
        {
            if (machine == null)
            {
                return;
            }

            var pcName = machine.Name;
            var ipAddress = machine.IPAddress;
            var domain = (machine.Domain ?? string.Empty).Trim();
            var userName = (machine.UserName ?? string.Empty).Trim();
            var password = machine.Password ?? string.Empty;
            int configuredPort;
            var hasConfiguredPort = int.TryParse((machine.RdpPort ?? string.Empty).Trim(), out configuredPort) && configuredPort > 0 && configuredPort <= 65535;

            if (string.IsNullOrWhiteSpace(ipAddress))
            {
                LoggerViewModel.Log(string.Format("Cannot connect to remote desktop {0}: its IP address is unknown.", pcName), Colors.Red);
                return;
            }

            if (userName.Length == 0 || password.Length == 0)
            {
                LoggerViewModel.Log(string.Format("Cannot connect to remote desktop {0}: set User Name and Password on the Properties tab first.", pcName), Colors.Red);
                return;
            }

            if (!HostList.ContainsKey(pcName))
            {
                var sp = new StackPanel();
                var bt = new Button { Content = pcName };
                bt.Click += delegate
                {
                    // not full screen
                    bool meIsFullScreen = false;
                    // The StackPanel
                    UIElement meControl = null;
                    for (int i = 0; i < this.PCBox.Children.Count; i++)
                    {
                        if (bt.Parent.Equals(this.PCBox.Children[i]))
                        {
                            meControl = this.PCBox.Children[i];
                        }
                        else
                        {
                            if (this.PCBox.Children[i].Visibility == Visibility.Collapsed)
                            {
                                meIsFullScreen = true;
                            }    
                        }
                    }

                    var wfhControl = (meControl as StackPanel).Children[1] as WindowsFormsHost;
                    if(meIsFullScreen)
                    {
                        //wfhControl.Width = 750;
                        //wfhControl.Height = 450;
                        wfhControl.Width = this.ActualWidth/2;
                        wfhControl.Height = this.ActualHeight/2;
                    }
                    else
                    {
                        wfhControl.Width = this.ActualWidth;
                        wfhControl.Height = this.ActualHeight - 25;
                    }

                    for (int i = 0; i < this.PCBox.Children.Count; i++)
                    {
                        if (bt.Parent != this.PCBox.Children[i])
                        {
                            if (meIsFullScreen)
                            {
                                this.PCBox.Children[i].Visibility = Visibility.Visible;
                            }
                            else
                            {
                                this.PCBox.Children[i].Visibility = Visibility.Collapsed;
                            }
                        }
                    }
                };

                sp.Children.Add(bt);
                // The scripting-safe control class refuses to connect (instant local disconnect, code 1); desktop apps must use NotSafeForScripting.
                var termServ = new AxMSTSCLib.AxMsRdpClient7NotSafeForScripting();
                termServ.Size = new System.Drawing.Size(1280,768);
                //termServ.ClientSizeChanged += delegate { MessageBox.Show("Clientsize changed"); };

                
                var wfh = new WindowsFormsHost {Child = termServ};
                if (HostList.Count == 0)
                {
                    wfh.Width = this.ActualWidth;
                    wfh.Height = this.ActualHeight - 25;
                }
                else
                {
                    var wfhFirstChild = (PCBox.Children[0] as StackPanel).Children[1] as WindowsFormsHost;
                    //wfhFirstChild.Width = 750;
                    //wfhFirstChild.Height = 450;
                    wfhFirstChild.Width = this.ActualWidth / 2;
                    wfhFirstChild.Height = this.ActualHeight / 2;
                    //wfh.Width = 750;
                    //wfh.Height = 450;
                    wfh.Width = this.ActualWidth / 2;
                    wfh.Height = this.ActualHeight / 2;
                }

                sp.Children.Add(wfh);
                PCBox.Children.Add(sp);
                HostList.Add(pcName, sp);

                termServ.OnConnected += (s, e) =>
                    LoggerViewModel.Log(string.Format("Remote desktop {0} connected, logging in...", pcName));
                termServ.OnLoginComplete += (s, e) =>
                    LoggerViewModel.Log(string.Format("Remote desktop {0} login complete.", pcName), Colors.Green);
                termServ.OnDisconnected += (s, e) =>
                {
                    string reason;
                    try
                    {
                        reason = termServ.GetErrorDescription((uint)e.discReason, (uint)termServ.ExtendedDisconnectReason);
                    }
                    catch (Exception)
                    {
                        reason = "reason code " + e.discReason;
                    }

                    // 1 = local disconnect, 2 = remote disconnect by user; both are intentional.
                    var intentional = e.discReason == 1 || e.discReason == 2;
                    LoggerViewModel.Log(
                        string.Format("Remote desktop {0} disconnected (code {1}, extended code {2}): {3}", pcName, e.discReason, termServ.ExtendedDisconnectReason, reason),
                        intentional ? Colors.Black : Colors.Red);
                };
                termServ.OnFatalError += (s, e) =>
                    LoggerViewModel.Log(string.Format("Remote desktop {0} fatal error: code {1}", pcName, e.errorCode), Colors.Red);
                termServ.OnLogonError += (s, e) =>
                    LoggerViewModel.Log(string.Format("Remote desktop {0} logon error: code {1}", pcName, e.lError), Colors.Red);
                termServ.OnWarning += (s, e) =>
                    LoggerViewModel.Log(string.Format("Remote desktop {0} warning: code {1}", pcName, e.warningCode), Colors.Red);

                Action<string, int> connectOnPort = (server, port) =>
                {
                    try
                    {
                        LoggerViewModel.Log(string.Format("Connecting to remote desktop {0}: protocol=RDP, ip={1}, port={2}, username={3}\\{4}, password={5}, credssp=yes, server authentication=connect anyway", pcName, server, port, domain, userName, password));

                        termServ.Server = server;
                        termServ.Domain = domain;
                        termServ.UserName = userName;
                        ((IMsTscNonScriptable)termServ.GetOcx()).ClearTextPassword = password;

                        termServ.AdvancedSettings2.RDPPort = port;
                        termServ.AdvancedSettings7.EnableCredSspSupport = true;
                        // 0 = connect even if server authentication fails
                        termServ.AdvancedSettings5.AuthenticationLevel = 0;
                        termServ.AdvancedSettings.allowBackgroundInput = -1;
                        termServ.Connect();
                    }
                    catch (Exception ex)
                    {
                        LoggerViewModel.Log(string.Format("Cannot connect to remote desktop {0}: {1}", pcName, ex.Message), Colors.Red);
                    }
                };

                // Without a configured port, machines may listen on 5616 or the default 3389, and a wrong port gives no error, only a blank screen.
                Action connect = () =>
                {
                    var server = ipAddress.Trim();
                    if (hasConfiguredPort)
                    {
                        connectOnPort(server, configuredPort);
                        return;
                    }

                    Task.Run(() => ChooseRdpPort(pcName, server)).ContinueWith(t =>
                        this.Dispatcher.BeginInvoke((Action)(() => connectOnPort(server, t.Result))));
                };

                // The ActiveX control only accepts settings and Connect once its window handle exists, i.e. after the host is loaded.
                if (wfh.IsLoaded)
                {
                    connect();
                }
                else
                {
                    RoutedEventHandler onLoaded = null;
                    onLoaded = (s, e) =>
                    {
                        wfh.Loaded -= onLoaded;
                        connect();
                    };
                    wfh.Loaded += onLoaded;
                }
            }
        }

        private static int ChooseRdpPort(string pcName, string server)
        {
            foreach (var port in new[] { PreferredRdpPort, DefaultRdpPort })
            {
                if (CanConnectTcp(server, port, 2000))
                {
                    return port;
                }
            }

            LoggerViewModel.Log(string.Format("Remote desktop {0}: {1} is not reachable on port {2} or {3}.", pcName, server, PreferredRdpPort, DefaultRdpPort), Colors.Red);
            return PreferredRdpPort;
        }

        private static bool CanConnectTcp(string host, int port, int timeoutMilliseconds)
        {
            using (var tcp = new System.Net.Sockets.TcpClient())
            {
                try
                {
                    var result = tcp.BeginConnect(host, port, null, null);
                    return result.AsyncWaitHandle.WaitOne(timeoutMilliseconds) && tcp.Connected;
                }
                catch (Exception)
                {
                    return false;
                }
            }
        }

        private void UserControl_SizeChanged(object sender, SizeChangedEventArgs e)
        {
            if (HostList.Count > 0)
            {
                if (HostList.Count == 1)
                {
                    UIElement meControl = this.PCBox.Children[0];
                    var wfh = (meControl as StackPanel).Children[1] as WindowsFormsHost;
                    wfh.Width = this.ActualWidth;
                    wfh.Height = this.ActualHeight - 25;
                }
                else
                {
                    // not full screen
                    bool anyOneIsFullScreen = false;
                    UIElement fullScreenControl = null;
                    // The StackPanel
                    for (int i = 0; i < this.PCBox.Children.Count; i++)
                    {
                        if (this.PCBox.Children[i].Visibility == Visibility.Visible)
                        {
                            fullScreenControl = this.PCBox.Children[i];
                        }
                        if (this.PCBox.Children[i].Visibility == Visibility.Collapsed)
                        {
                            anyOneIsFullScreen = true;
                        }
                    }

                    var wfhControl = fullScreenControl == null
                                         ? null
                                         : (fullScreenControl as StackPanel).Children[1] as WindowsFormsHost;
                    if (anyOneIsFullScreen)
                    {
                        wfhControl.Width = this.ActualWidth;
                        wfhControl.Height = this.ActualHeight - 25;
                        for (int i = 0; i < this.PCBox.Children.Count; i++)
                        {
                            if (!fullScreenControl.Equals(this.PCBox.Children[i]))
                            {
                                var eachWfhControl =
                                    (this.PCBox.Children[i] as StackPanel).Children[1] as WindowsFormsHost;
                                eachWfhControl.Width = this.ActualWidth/2;
                                eachWfhControl.Height = this.ActualHeight/2 - 50;
                            }
                        }
                    }
                    else
                    {
                        for (int i = 0; i < this.PCBox.Children.Count; i++)
                        {
                            var eachWfhControl = (this.PCBox.Children[i] as StackPanel).Children[1] as WindowsFormsHost;
                            eachWfhControl.Width = this.ActualWidth / 2;
                            eachWfhControl.Height = this.ActualHeight / 2 - 50;    
                        }
                    }
                }
            }
        }
    }
}
