using System;
using System.IO;
using System.Linq;
using System.Reflection;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Documents;
using System.Windows.Threading;
using TestRunner.Utilities;
using TestRunner.Views;

internal static class ServerCreationCheck
{
    [STAThread]
    private static int Main()
    {
        string configPath = Path.GetTempFileName();
        MainWindow window = null;
        try
        {
            SettingsHelper.SetConfigFilePath(configPath);
            typeof(Application).GetField("_resourceAssembly", BindingFlags.Static | BindingFlags.NonPublic)
                .SetValue(null, typeof(MainWindow).Assembly);
            new Application { ShutdownMode = ShutdownMode.OnExplicitShutdown };
            window = new MainWindow
            {
                Left = -10000, Top = -10000, ShowInTaskbar = false, ShowActivated = false
            };
            typeof(MainWindow).Assembly.GetType("TestRunner.ViewModels.TestCasesViewModel")
                .GetProperty("ServerPort").SetValue(null, "0", null);
            window.Show();
            Pump(window);

            var page = (StartPage)typeof(MainWindow).GetField("startPage", BindingFlags.Instance | BindingFlags.NonPublic)
                .GetValue(window);
            Hyperlink link = GetLink(page);
            Check(link.IsEnabled && ((Run)link.Inlines.FirstInline).Text == "New Server...", "Initial server action state.");
            page.RaiseCreateServerEvent();
            Pump(window);
            Check(!window.CanCreateServer && !link.IsEnabled, "Server action must be disabled after creation.");
            Check(((Run)link.Inlines.FirstInline).Text == "New Server... (Running)", "Running label must be visible.");
            Check(link.Foreground.ToString() == SystemColors.GrayTextBrush.ToString(), "Running action must be grey.");
            page.RaiseCreateServerEvent();
            Pump(window);
            Check(!window.CanCreateServer, "Duplicate creation must be ignored.");

            var reopenedPage = new StartPage();
            var host = new ContentControl { Content = reopenedPage };
            var panel = (Panel)window.Content;
            panel.Children.Add(host);
            Pump(window);
            Hyperlink reopenedLink = GetLink(reopenedPage);
            Check(!reopenedLink.IsEnabled && ((Run)reopenedLink.Inlines.FirstInline).Text == "New Server... (Running)",
                "Reopened welcome page must retain the running state.");
            Console.WriteLine("PASS: welcome server creation, disabled grey action, running label, duplicate creation, and reopened welcome state.");
            return 0;
        }
        catch (Exception exception)
        {
            Console.Error.WriteLine(exception);
            return 1;
        }
        finally
        {
            if (window != null) window.Close();
            File.Delete(configPath);
        }
    }

    private static Hyperlink GetLink(StartPage page)
    {
        var root = (StackPanel)((Grid)page.Content).Children[0];
        var text = (TextBlock)((StackPanel)root.Children[1]).Children[1];
        return text.Inlines.OfType<Hyperlink>().Single();
    }

    private static void Pump(Window window)
    {
        window.Dispatcher.Invoke(DispatcherPriority.ApplicationIdle, new Action(delegate { }));
    }

    private static void Check(bool success, string message)
    {
        if (!success) throw new InvalidOperationException(message);
    }
}