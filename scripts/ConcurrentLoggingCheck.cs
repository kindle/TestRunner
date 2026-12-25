// Compile as a console application referencing WindowsBase and PresentationFramework, and pass the built TestRunner executable path.
// Logs from several threads and the UI thread at once, as client runs do.
using System;
using System.Collections.Generic;
using System.ComponentModel;
using System.Linq;
using System.Reflection;
using System.Threading;
using System.Windows.Threading;

internal static class ConcurrentLoggingCheck
{
    private const int WorkerCount = 4;
    private const int MessageCount = 500;

    [STAThread]
    private static int Main(string[] args)
    {
        try
        {
            Type type = Assembly.LoadFrom(System.IO.Path.GetFullPath(args[0])).GetType("TestRunner.ViewModels.LoggerViewModel", true);
            object logger = Activator.CreateInstance(type);
            var log = (Action<string>)Delegate.CreateDelegate(typeof(Action<string>), type.GetMethod("Log", new[] { typeof(string) }));
            var view = (ICollectionView)type.GetProperty("LogsModelICollectionView").GetValue(logger, null);

            Thread[] workers = Enumerable.Range(0, WorkerCount).Select(worker => new Thread(() =>
            {
                for (int i = 0; i < MessageCount; i++) log("worker" + worker + " " + i);
            }) { IsBackground = true }).ToArray();
            foreach (Thread worker in workers) worker.Start();

            for (int i = 0; i < MessageCount; i++)
            {
                log("ui " + i);
                Pump();
            }

            DateTime deadline = DateTime.Now.AddMinutes(1);
            while (workers.Any(worker => worker.IsAlive))
            {
                Assert(DateTime.Now < deadline, "Logging threads are blocked.");
                Pump();
            }

            Pump();
            List<string> messages = view.Cast<object>()
                .Select(item => (string)item.GetType().GetProperty("Message").GetValue(item, null)).ToList();
            foreach (string source in Enumerable.Range(0, WorkerCount).Select(worker => "worker" + worker).Concat(new[] { "ui" }))
            {
                // Messages look like "01:02:03 PM: worker0 12".
                int[] numbers = messages.Where(message => message.Contains(": " + source + " "))
                    .Select(message => int.Parse(message.Substring(message.LastIndexOf(' ') + 1))).ToArray();
                Assert(numbers.SequenceEqual(Enumerable.Range(0, MessageCount)),
                    source + ": expected every message once and in order, found " + numbers.Length);
            }

            Assert(messages.Count == (WorkerCount + 1) * MessageCount, "Unexpected messages: " + messages.Count);
            Console.WriteLine("PASS: concurrent logs are all shown once and in order.");
            return 0;
        }
        catch (Exception exception)
        {
            Console.Error.WriteLine(exception);
            return 1;
        }
    }

    private static void Pump()
    {
        Dispatcher.CurrentDispatcher.Invoke(DispatcherPriority.ApplicationIdle, new Action(delegate { }));
    }

    private static void Assert(bool condition, string message)
    {
        if (!condition)
        {
            throw new InvalidOperationException(message);
        }
    }
}
