namespace TestRunner.Utilities
{
    using System;
    using System.Collections.Generic;
    using System.IO;
    using System.Reflection;

    [Serializable]
    public sealed class DiscoveredTestMember
    {
        public string Name;
        public string ID;
        public int? Priority;
        public string Owner;
        public string Description;
        public bool Ignore;
        public Dictionary<string, string> Properties = new Dictionary<string, string>();
    }

    // Only serializable metadata leaves the discovery domain, never assemblies or types.
    public sealed class TestAssemblyDiscovery : MarshalByRefObject
    {
        internal static List<DiscoveredTestMember> Load(string assemblyPath)
        {
            assemblyPath = Path.GetFullPath(assemblyPath);
            if (PythonTestProject.IsPythonProject(assemblyPath))
            {
                return PythonTestProject.Discover(assemblyPath);
            }

            NativeTestAssembly nativeTests = NativeTestAssembly.Open(assemblyPath);
            if (nativeTests != null)
            {
                return nativeTests.Discover();
            }

            AppDomain domain = AppDomain.CreateDomain("Test discovery " + Guid.NewGuid(), null,
                new AppDomainSetup { ApplicationBase = Path.GetDirectoryName(assemblyPath) });
            try
            {
                var discovery = (TestAssemblyDiscovery)domain.CreateInstanceFromAndUnwrap(
                    typeof(TestAssemblyDiscovery).Assembly.Location, typeof(TestAssemblyDiscovery).FullName);
                return discovery.Discover(assemblyPath);
            }
            finally
            {
                AppDomain.Unload(domain);
            }
        }

        public List<DiscoveredTestMember> Discover(string assemblyPath)
        {
            var members = new List<DiscoveredTestMember>();
            // Reflection-only loading ignores bitness, so a 64-bit process can read x86 tests and vice versa.
            // Dependencies are not resolved automatically in this context.
            string directory = Path.GetDirectoryName(assemblyPath);
            AppDomain.CurrentDomain.ReflectionOnlyAssemblyResolve += (sender, e) => ResolveDependency(directory, e.Name);
            Assembly assembly = Assembly.ReflectionOnlyLoadFrom(assemblyPath);
            foreach (Type type in assembly.GetTypes())
            {
                foreach (MemberInfo member in type.GetMembers())
                {
                    var test = new DiscoveredTestMember();
                    foreach (CustomAttributeData attribute in member.GetCustomAttributesData())
                    {
                        switch (attribute.AttributeType.FullName)
                        {
                            case "Microsoft.VisualStudio.TestTools.UnitTesting.TestMethodAttribute":
                                test.Name = member.Name;
                                test.ID = member.DeclaringType.FullName + "." + member.Name;
                                break;
                            case "Microsoft.VisualStudio.TestTools.UnitTesting.PriorityAttribute":
                                test.Priority = (int)attribute.ConstructorArguments[0].Value;
                                break;
                            case "Microsoft.VisualStudio.TestTools.UnitTesting.OwnerAttribute":
                                test.Owner = attribute.ConstructorArguments[0].Value.ToString();
                                break;
                            case "Microsoft.VisualStudio.TestTools.UnitTesting.DescriptionAttribute":
                                test.Description = attribute.ConstructorArguments[0].Value.ToString().Replace("\r\n", "");
                                break;
                            case "Microsoft.VisualStudio.TestTools.UnitTesting.IgnoreAttribute":
                                test.Ignore = true;
                                break;
                            case "Microsoft.VisualStudio.TestTools.UnitTesting.TestPropertyAttribute":
                                test.Properties[attribute.ConstructorArguments[0].Value.ToString()] =
                                    attribute.ConstructorArguments[1].Value.ToString();
                                break;
                        }
                    }

                    if (test.Name != null || test.Priority.HasValue || test.Properties.Count > 0)
                    {
                        members.Add(test);
                    }
                }
            }

            return members;
        }

        private static Assembly ResolveDependency(string directory, string assemblyName)
        {
            string path = Path.Combine(directory, new AssemblyName(assemblyName).Name);
            foreach (string extension in new[] { ".dll", ".exe" })
            {
                if (File.Exists(path + extension))
                {
                    return Assembly.ReflectionOnlyLoadFrom(path + extension);
                }
            }

            return Assembly.ReflectionOnlyLoad(AppDomain.CurrentDomain.ApplyPolicy(assemblyName));
        }
    }
}