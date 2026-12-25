using System;
using System.IO;
using System.Reflection;

internal static class AdsConfigCheck
{
    private static int Main(string[] args)
    {
        if (args.Length != 2)
        {
            Console.Error.WriteLine("Provide an RTC assembly path and type name.");
            return 1;
        }

        string directory = Path.Combine(Path.GetTempPath(), "ads-config-check-" + Guid.NewGuid().ToString("N"));
        Directory.CreateDirectory(directory);
        AppDomain domain = null;
        try
        {
            string assemblyPath = Path.Combine(directory, Path.GetFileName(args[0]));
            File.Copy(args[0], assemblyPath);
            domain = AppDomain.CreateDomain("ADS config check");
            var checker = (Checker)domain.CreateInstanceAndUnwrap(typeof(Checker).Assembly.FullName, typeof(Checker).FullName);
            checker.Run(assemblyPath, args[1]);
            return 0;
        }
        catch (Exception error)
        {
            Console.Error.WriteLine(error);
            return 1;
        }
        finally
        {
            if (domain != null) AppDomain.Unload(domain);
            Directory.Delete(directory, true);
        }
    }

    public sealed class Checker : MarshalByRefObject
    {
        public void Run(string assemblyPath, string typeName)
        {
            string configPath = Path.Combine(Path.GetDirectoryName(assemblyPath), "ADS.ini");
            File.WriteAllText(configPath, "[ADSSettings]\nADSIP=192.0.2.1\nSITFEED=CUSTOM_SIT\nPRODFEED=CUSTOM_PROD\n");
            Type rtc = Assembly.LoadFrom(assemblyPath).GetType(typeName, true);
            Check((string)rtc.GetProperty("Sit").GetValue(null, null) == "CUSTOM_SIT", "custom SIT feed");
            Check((string)rtc.GetProperty("Prod").GetValue(null, null) == "CUSTOM_PROD", "custom production feed");
            MethodInfo read = rtc.GetMethod("ReadAdsSetting", BindingFlags.NonPublic | BindingFlags.Static);
            Check((string)read.Invoke(null, new object[] { "ADSIP" }) == "192.0.2.1", "custom ADS host");
            File.WriteAllText(configPath, "[ADSSettings]\nSITFEED=\n");
            ExpectMissing(read, "SITFEED", configPath);
            ExpectMissing(read, "PRODFEED", configPath);
            File.Delete(configPath);
            ExpectMissing(read, "ADSIP", configPath);
            Console.WriteLine("PASS: configuration uses the assembly directory, independent of the working directory.");
        }
    }

    private static void ExpectMissing(MethodInfo read, string key, string path)
    {
        try
        {
            read.Invoke(null, new object[] { key });
        }
        catch (TargetInvocationException error)
        {
            Check(error.InnerException is InvalidOperationException && error.InnerException.Message.Contains(key)
                && error.InnerException.Message.Contains(path), "missing " + key);
            return;
        }
        throw new InvalidOperationException("Missing setting was accepted: " + key);
    }

    private static void Check(bool condition, string name)
    {
        if (!condition)
        {
            throw new InvalidOperationException(name);
        }
        Console.WriteLine("PASS: " + name);
    }
}