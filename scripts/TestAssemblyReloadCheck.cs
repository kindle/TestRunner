// Compile as an x86 console application and pass the built TestRunner executable path.
using System;
using System.CodeDom.Compiler;
using System.Collections;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Reflection;
using Microsoft.CSharp;

internal static class TestAssemblyReloadCheck
{
    private const BindingFlags InstanceFlags = BindingFlags.Instance | BindingFlags.Public | BindingFlags.NonPublic;

    [STAThread]
    private static int Main(string[] args)
    {
        string directory = Path.Combine(Path.GetTempPath(), "TestAssemblyReloadCheck_" + Guid.NewGuid().ToString("N"));
        Directory.CreateDirectory(directory);
        try
        {
            Assembly runner = Assembly.LoadFrom(Path.GetFullPath(args[0]));
            Type viewModelType = runner.GetType("TestRunner.ViewModels.TestCasesViewModel", true);
            object viewModel = Activator.CreateInstance(viewModelType, true);
            string assemblyPath = Path.Combine(directory, "ReloadFixture.dll");

            CompileFixture(assemblyPath, "OldTest", true);
            Load(viewModelType, viewModel, assemblyPath);
            AssertNames(viewModelType, viewModel, "OldTest");
            object oldTest = Tests(viewModelType, viewModel).Single();
            Assert((int)Property(oldTest, "Priority") == 2, "Priority metadata");
            Assert((string)Property(oldTest, "Owner") == "owner", "Owner metadata");
            Assert((string)Property(oldTest, "Description") == "description", "Description metadata");
            Assert((bool)Property(oldTest, "Ignore"), "Ignore metadata");
            Assert((string)Property(oldTest, "Custom1") == "case-1", "Custom property metadata");
            Assert((string)Property(oldTest, "ID") == "Fixture.Tests.OldTest", "Test ID metadata");

            // Overwrite the same path without changing assembly name or version.
            CompileFixture(assemblyPath, "NewTest", false);
            Load(viewModelType, viewModel, assemblyPath);
            AssertNames(viewModelType, viewModel, "NewTest");
            Assert(((IEnumerable)viewModelType.GetMethod("GetPriorities", InstanceFlags)
                .Invoke(viewModel, null)).Cast<int>().SequenceEqual(new[] { 0 }), "Default priority replaces stale priorities");
            var priorities = new Dictionary<int, bool> { { 0, true } };
            viewModelType.GetMethod("FilterTestCase", InstanceFlags, null,
                new[] { typeof(Dictionary<int, bool>), typeof(bool), typeof(string) }, null)
                .Invoke(viewModel, new object[] { priorities, false, "" });
            Assert(((IEnumerable)viewModelType.GetProperty("TestCasesModelICollectionView", InstanceFlags)
                .GetValue(viewModel, null)).Cast<object>().Count() == 1, "Tests without priority are visible in Explorer");

            viewModelType.GetMethod("FilterTestCase", InstanceFlags, null,
                new[] { typeof(Dictionary<int, bool>), typeof(bool), typeof(string) }, null)
                .Invoke(viewModel, new object[] { new Dictionary<int, bool> { { 2, true } }, false, "" });

            string snapshot = Path.Combine(directory, "snapshot");
            Directory.CreateDirectory(snapshot);
            string snapshotPath = Path.Combine(snapshot, "ReloadFixture.dll");
            CompileFixture(snapshotPath, "NewestTest", true);
            Load(viewModelType, viewModel, snapshotPath);
            AssertNames(viewModelType, viewModel, "NewestTest");

            CompileFixture(assemblyPath, null, false);
            Load(viewModelType, viewModel, assemblyPath);
            AssertNames(viewModelType, viewModel);
            Assert(!AppDomain.CurrentDomain.GetAssemblies().Any(assembly => assembly.GetName().Name == "ReloadFixture"),
                "Test assemblies must not remain loaded in the runner domain");

            if (args.Length > 1)
            {
                Load(viewModelType, viewModel, Path.GetFullPath(args[1]));
                string[] names = Tests(viewModelType, viewModel).Select(test => (string)Property(test, "Name")).ToArray();
                Assert(names.Length > 0, "Real assembly discovery");
                Console.WriteLine("Discovered real assembly tests: " + string.Join(", ", names));
            }

            Directory.Delete(directory, true);
            Console.WriteLine("PASS: same-path rebuild, new snapshot, removed tests, no priorities, metadata, and released DLLs.");
            return 0;
        }
        catch (Exception exception)
        {
            Console.Error.WriteLine(exception);
            return 1;
        }
        finally
        {
            if (Directory.Exists(directory))
            {
                Directory.Delete(directory, true);
            }
        }
    }

    private static void Load(Type type, object viewModel, string path)
    {
        type.GetProperty("LocalTestDllUrl", BindingFlags.Public | BindingFlags.Static).SetValue(null, path, null);
        type.GetMethod("LoadAssembly", InstanceFlags).Invoke(viewModel, null);
        type.GetMethod("LoadTests", InstanceFlags).Invoke(viewModel, new object[] { "CaseID", "", "" });
    }

    private static object[] Tests(Type type, object viewModel)
    {
        return ((IEnumerable)type.GetProperty("TestCasesModel", InstanceFlags).GetValue(viewModel, null)).Cast<object>().ToArray();
    }

    private static object Property(object instance, string name)
    {
        return instance.GetType().GetProperty(name).GetValue(instance, null);
    }

    private static void AssertNames(Type type, object viewModel, params string[] names)
    {
        Assert(Tests(type, viewModel).Select(test => (string)Property(test, "Name")).SequenceEqual(names),
            "Expected latest tests: " + string.Join(", ", names));
    }

    private static void Assert(bool condition, string message)
    {
        if (!condition)
        {
            throw new InvalidOperationException(message);
        }
    }

    private static void CompileFixture(string path, string name, bool metadata)
    {
        // Attribute stand-ins keep this regression independent of external MSTest packages or live services.
        string source = @"
using System;
[assembly: System.Reflection.AssemblyVersion(""1.0.0.0"")]
namespace Microsoft.VisualStudio.TestTools.UnitTesting {
    public class TestMethodAttribute : Attribute {}
    public class IgnoreAttribute : Attribute {}
    public class PriorityAttribute : Attribute { public PriorityAttribute(int value) {} }
    public class OwnerAttribute : Attribute { public OwnerAttribute(string value) {} }
    public class DescriptionAttribute : Attribute { public DescriptionAttribute(string value) {} }
    public class TestPropertyAttribute : Attribute { public TestPropertyAttribute(string name, string value) {} }
}
namespace Fixture {
    using Microsoft.VisualStudio.TestTools.UnitTesting;
    public class Tests { " + (name == null ? "" :
            "[TestMethod] " + (metadata ? "[Priority(2), Owner(\"owner\"), Description(\"description\"), Ignore, TestProperty(\"CaseID\", \"case-1\")] " : "") +
            "public void " + name + "() {}") + @" }
}";
        using (var provider = new CSharpCodeProvider())
        {
            var parameters = new CompilerParameters(new[] { "System.dll" }, path)
            {
                CompilerOptions = "/target:library /platform:x86",
                GenerateInMemory = false
            };
            CompilerResults results = provider.CompileAssemblyFromSource(parameters, source);
            if (results.Errors.HasErrors)
            {
                throw new InvalidOperationException(string.Join(Environment.NewLine,
                    results.Errors.Cast<CompilerError>().Select(error => error.ToString())));
            }
        }
    }
}