using System;
using System.Collections.Generic;
using System.Net;
using System.Text;
using System.Threading;
using System.Xml.Linq;
using static System.Net.Mime.MediaTypeNames;
namespace CCCCPD
{
    /// <summary>
    /// Summary description for ServiceLocatorClass.
    /// </summary>
    public class ServiceLocatorClass
    {
        public static Action<string>? Logger { private get; set; }

        static private SSLConfig.Context context = null;
        static private SSLRecord.RecordServicePool rsp = null;
        static private SSLConfig.ContextPool cp = null;
        private static readonly object locker = new object();
        static ServiceLocatorClass()
        {
            lock (locker)
            {
                LogMessage(string.Format("init service locator bailin"));

                string pcname = Dns.GetHostName().ToUpper();
                string user = pcname;
                SSLConfig.SSLContext sslContext = new SSLConfig.SSLContext();
                sslContext.Disconnect();
                sslContext.UserName = user + "-TEST-CCC";
                //sslContext.PortNumber = 14002;
                //sslContext.HostList = "10.53.145.159";
                LogMessage(string.Format("username:{0},{1}", sslContext.UserName, sslContext.PortNumber));
                sslContext.Connect();
                Thread.Sleep(100);

                rsp = new SSLRecord.RecordServicePoolClass();
                rsp.RecordServicePoolInfo += new SSLRecord._IRecordServicePoolEvents_RecordServicePoolInfoEventHandler(rsp_RecordServicePoolInfo);
                rsp.RecordServicePoolNameAdded += new SSLRecord._IRecordServicePoolEvents_RecordServicePoolNameAddedEventHandler(rsp_RecordServicePoolNameAdded);
                Thread.Sleep(500);
            }
        }
        public static string serviceName
        {
            get
            {
                //lock(rsp)
                System.Threading.Thread.Sleep(100);
                System.Windows.Forms.Application.DoEvents();
                LogMessage(string.Format("start to get service name"));
                string svc = "";
                try
                {
                    if (System.Threading.Monitor.TryEnter(locker, 60000))
                    {
                        while (rsp.Count == 0)
                        {
                            LogMessage(string.Format("Services available = {0} {1}", rsp.Count, rsp.Text));
                            System.Threading.Thread.Sleep(1000);
                            System.Windows.Forms.Application.DoEvents();
                        }

                        string pcname = Dns.GetHostName();
                        string service = "ELEKTRON_DD";


                        if (rsp.HasService(service))
                        {
                            svc = service;
                        }
                        else
                        {
                            svc = "ELEKTRON_DD";
                        }
                    }
                }
                finally
                {
                    System.Threading.Monitor.Exit(locker);
                }
                LogMessage(string.Format("service name returned:{0}", svc));
                return svc;
            }
        }

        static private void rsp_RecordServicePoolInfo(string Text)
        {
            LogMessage(Text);
        }

        static private void rsp_RecordServicePoolNameAdded(string Name)
        {
            LogMessage("Added" + Name);
        }

        static void context_ContextConnectionEstablished(SSLConfig.Context cxt, string Text)
        {
            LogMessage("ADS connected");
        }

        static void context_ContextConnectionLost(SSLConfig.Context cxt, string Text)
        {
            LogMessage("ADS disconnected");
        }

        private static void LogMessage(string message)
        {
            if (Logger != null)
            {
                Logger(message);
            }
            else
            {
                Console.WriteLine(message);
            }
        }
    }
}
