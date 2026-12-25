using System;
using System.IO;
using System.Linq;
using System.Reflection;

internal static class SycWeekendCheck
{
    private static int Main(string[] args)
    {
        try
        {
            string directory = Path.GetDirectoryName(Path.GetFullPath(args[0]));
            AppDomain.CurrentDomain.AssemblyResolve += (sender, eventArgs) =>
            {
                string path = Path.Combine(directory, new AssemblyName(eventArgs.Name).Name + ".dll");
                return File.Exists(path) ? Assembly.LoadFrom(path) : null;
            };

            Assembly assembly = Assembly.LoadFrom(args[0]);
            string className = args.Length > 1 ? args[1] : "syc.test.Test_Data";
            Type testClass = assembly.GetType(className, true);
            MethodInfo initializer = testClass.GetMethod("SkipWeekends");
            Assert(HasAttribute(initializer, "TestInitializeAttribute"), "Weekend guard must be a test initializer.");
            string[] testClassNames = args.Length > 2 ? args.Skip(2).ToArray() : new[] { className };
            foreach (string testClassName in testClassNames)
            {
                Type derivedClass = assembly.GetType(testClassName, true);
                Assert(HasAttribute(derivedClass.GetMethod("SkipWeekends"), "TestInitializeAttribute"),
                    testClassName + " must inherit the weekend initializer.");
                Assert(derivedClass.GetMethods().Any(method => HasAttribute(method, "TestMethodAttribute")),
                    testClassName + " must contain data tests.");
            }

            MethodInfo guard = testClass.GetMethod("EnsureWeekday", BindingFlags.Static | BindingFlags.NonPublic);
            DateTime monday = new DateTime(2026, 12, 7, 0, 0, 0, DateTimeKind.Utc);
            for (int day = 0; day < 7; day++)
            {
                DateTime date = monday.AddDays(day);
                bool skipped = false;
                try
                {
                    guard.Invoke(null, new object[] { date });
                }
                catch (TargetInvocationException exception)
                {
                    Assert(exception.InnerException.GetType().Name == "AssertInconclusiveException", "Weekend must be inconclusive.");
                    skipped = true;
                }
                Assert(skipped == (date.DayOfWeek == DayOfWeek.Saturday || date.DayOfWeek == DayOfWeek.Sunday),
                    "Unexpected outcome for " + date.DayOfWeek + ".");
            }
            Console.WriteLine("PASS: " + className + " data tests skip Saturday and Sunday UTC, and weekdays proceed.");
            return 0;
        }
        catch (Exception exception)
        {
            Console.Error.WriteLine(exception);
            return 1;
        }
    }

    private static bool HasAttribute(MethodInfo method, string name)
    {
        return method.GetCustomAttributes(false).Any(attribute => attribute.GetType().Name == name);
    }

    private static void Assert(bool condition, string message)
    {
        if (!condition) throw new InvalidOperationException(message);
    }
}