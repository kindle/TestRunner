// Compile as an x86 console application referencing the built TestRunner executable and WPF assemblies.
using System;
using System.IO;
using System.Reflection;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Data;
using System.Windows.Media;
using System.Windows.Threading;
using TestRunner.Models;
using TestRunner.Utilities;
using TestRunner.ViewModels;
using TestRunner.Views;

internal static class ScheduleClientSelectionCheck
{
    [STAThread]
    private static int Main()
    {
        string configPath = Path.GetTempFileName();
        ScheduleSettings remote = null;
        ScheduleSettings local = null;
        try
        {
            File.WriteAllText(configPath, "[RunSettings]\r\nAutoSendEmail=false\r\nAutoRerunTimes=0\r\n");
            SettingsHelper.SetConfigFilePath(configPath);
            typeof(Application).GetField("_resourceAssembly", BindingFlags.Static | BindingFlags.NonPublic)
                .SetValue(null, typeof(ScheduleSettings).Assembly);
            new Application { ShutdownMode = ShutdownMode.OnExplicitShutdown };

            var client = new TestMachine
            {
                Name = "client-one", DisplayName = "Client One", State = TestMachineState.Free, IsChecked = true
            };
            var clients = new ObservableCollectionWrapper<TestMachine> { client };
            TestMachinesViewModel.ClientsModel = clients;

            local = new ScheduleSettings();
            Assert(((FrameworkElement)local.FindName("ClientSelection")).Visibility == Visibility.Collapsed,
                "Local scheduling must not display the client list.");

            remote = new ScheduleSettings(true)
            {
                ShowInTaskbar = false, ShowActivated = false,
                WindowStartupLocation = WindowStartupLocation.Manual, Left = -10000, Top = -10000
            };
            remote.Show();
            Pump(remote);
            var list = (ListBox)remote.FindName("ClientList");
            Assert(ReferenceEquals(list.ItemsSource, clients), "Scheduling must use the existing client collection.");
            Assert(((FrameworkElement)remote.FindName("ClientSelection")).IsVisible, "Remote client list must be visible.");
            var row = (ListBoxItem)list.ItemContainerGenerator.ContainerFromIndex(0);
            var checkbox = FindChild<CheckBox>(row);
            var name = FindChild<TextBlock>(row);
            var icon = FindChild<Image>(row);
            Assert(checkbox.IsChecked == true, "Initial selection must match Client Explorer.");
            Assert(name.Text == "Client One" && icon.Source != null, "Client name and status icon must render.");
            Assert(list.ActualHeight < 60, "A single client must not leave a large empty list area.");
            var rerun = (ComboBox)remote.FindName("AutoRerun");
            double listBottom = list.TranslatePoint(new Point(0, list.ActualHeight), remote).Y;
            double rerunTop = rerun.TranslatePoint(new Point(0, 0), remote).Y;
            Assert(rerunTop - listBottom < 16, "Rerun settings must follow the client list without blank rows.");

            var explorerCheckbox = new CheckBox { DataContext = client };
            explorerCheckbox.SetBinding(CheckBox.IsCheckedProperty, new Binding("IsChecked") { Mode = BindingMode.TwoWay });
            checkbox.IsChecked = false;
            Pump(remote);
            Assert(!client.IsChecked && explorerCheckbox.IsChecked == false, "Dialog changes must update the shared selection.");
            explorerCheckbox.IsChecked = true;
            Pump(remote);
            Assert(checkbox.IsChecked == true, "Client Explorer changes must update the dialog selection.");

            var originalIcon = icon.Source;
            client.State = TestMachineState.Busy;
            client.DisplayName = "Renamed Client";
            clients.Add(new TestMachine { Name = "client-two", State = TestMachineState.Disconnected });
            Pump(remote);
            Assert(list.Items.Count == 2, "New clients must appear while scheduling.");
            Assert(name.Text == "Renamed Client" && !ReferenceEquals(originalIcon, icon.Source),
                "Client name and status changes must update the list.");
            clients.RemoveAt(1);
            Pump(remote);
            Assert(list.Items.Count == 1, "Removed clients must disappear while scheduling.");
            checkbox.IsChecked = false;
            remote.Close();
            Assert(!client.IsChecked, "Closing without running must preserve synchronized client choices.");
            Console.WriteLine("PASS: remote-only checklist, names/icons, two-way selection, live client updates, and cancel behavior.");
            return 0;
        }
        catch (Exception exception)
        {
            Console.Error.WriteLine(exception);
            return 1;
        }
        finally
        {
            if (remote != null) remote.Close();
            if (local != null) local.Close();
            File.Delete(configPath);
        }
    }

    private static void Pump(Window window)
    {
        window.UpdateLayout();
        window.Dispatcher.Invoke(DispatcherPriority.ApplicationIdle, new Action(delegate { }));
    }

    private static T FindChild<T>(DependencyObject parent) where T : DependencyObject
    {
        for (int i = 0; i < VisualTreeHelper.GetChildrenCount(parent); i++)
        {
            DependencyObject child = VisualTreeHelper.GetChild(parent, i);
            T match = child as T ?? FindChild<T>(child);
            if (match != null) return match;
        }
        return null;
    }

    private static void Assert(bool condition, string message)
    {
        if (!condition) throw new InvalidOperationException(message);
    }
}