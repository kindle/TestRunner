namespace TestRunner.Utilities
{
    using System;
    using System.Collections.Generic;
    using System.Diagnostics;
    using System.IO;
    using System.Linq;
    using System.Text;

    /// <summary>
    /// Native C++ test DLL (CppUnitTest.h). It has no .NET metadata, so tests are read from its "testdata" section without loading it.
    /// </summary>
    internal sealed class NativeTestAssembly
    {
        private const int ClrHeaderDirectoryIndex = 14;

        private readonly string path;
        private readonly byte[] image;
        private readonly bool is64Bit;
        private readonly ulong imageBase;
        private readonly List<Section> sections = new List<Section>();

        private NativeTestAssembly(string path, byte[] image, int peHeader)
        {
            this.path = path;
            this.image = image;
            int optionalHeader = peHeader + 24;
            this.is64Bit = Is64BitImage(image, optionalHeader);
            this.imageBase = this.is64Bit
                ? BitConverter.ToUInt64(image, optionalHeader + 24)
                : BitConverter.ToUInt32(image, optionalHeader + 28);

            int sectionHeader = optionalHeader + BitConverter.ToUInt16(image, peHeader + 20);
            for (int count = BitConverter.ToUInt16(image, peHeader + 6); count > 0; count--, sectionHeader += 40)
            {
                this.sections.Add(new Section
                {
                    Name = Encoding.ASCII.GetString(image, sectionHeader, 8).TrimEnd('\0'),
                    Address = BitConverter.ToUInt32(image, sectionHeader + 12),
                    Size = BitConverter.ToUInt32(image, sectionHeader + 16),
                    FileOffset = BitConverter.ToUInt32(image, sectionHeader + 20)
                });
            }
        }

        /// <summary>
        /// Open a native DLL
        /// </summary>
        /// <param name="path">DLL path</param>
        /// <returns>Native test assembly, or null when the file is a .NET assembly or not a Windows binary</returns>
        internal static NativeTestAssembly Open(string path)
        {
            byte[] image = File.ReadAllBytes(path);
            if (image.Length < 0x40 || image[0] != 'M' || image[1] != 'Z')
            {
                return null;
            }

            int peHeader = BitConverter.ToInt32(image, 0x3C);
            int optionalHeader = peHeader + 24;
            int clrHeader = optionalHeader + (Is64BitImage(image, optionalHeader) ? 112 : 96) + (ClrHeaderDirectoryIndex * 8);
            return BitConverter.ToUInt32(image, clrHeader) == 0 ? new NativeTestAssembly(path, image, peHeader) : null;
        }

        /// <summary>
        /// Discover tests from the MethodMetadata and MethodAttributeMetadata records declared in CppUnitTest.h
        /// </summary>
        /// <returns>Discovered tests; empty when the DLL contains none</returns>
        internal List<DiscoveredTestMember> Discover()
        {
            var tests = new Dictionary<string, DiscoveredTestMember>();
            DiscoveredTestMember current = null;
            int pointerSize = this.is64Bit ? 8 : 4;

            foreach (Section section in this.sections.Where(s => s.Name == "testdata"))
            {
                // The linker may pad between records, so look for a record tag at every pointer-aligned position.
                int end = (int)(section.FileOffset + section.Size) - (3 * pointerSize);
                for (int offset = (int)section.FileOffset; offset <= end; offset += pointerSize)
                {
                    int second = offset + pointerSize;
                    int third = second + pointerSize;
                    switch (this.ReadString(offset, Encoding.Unicode))
                    {
                        case "TestMethodInfo":
                            string fullName = this.ReadString(third, Encoding.Default).Replace("__GetTestMethodInfo_", string.Empty);
                            tests[fullName] = new DiscoveredTestMember
                            {
                                Name = this.ReadString(second, Encoding.Unicode),
                                // The rest of the runner, including clients, expects dot separated IDs.
                                ID = fullName.Replace("::", ".")
                            };
                            break;
                        case "TestMethodAttributeStart":
                            tests.TryGetValue(
                                this.ReadString(third, Encoding.Default).Replace("__GetMethodMetadata_", string.Empty), out current);
                            break;
                        case "TestMethodAttribute":
                            if (current != null)
                            {
                                AddAttribute(current, this.ReadString(second, Encoding.Unicode), this.ReadString(third, Encoding.Unicode));
                            }

                            break;
                    }
                }
            }

            return tests.Values.ToList();
        }

        /// <summary>
        /// Set up the process that runs one test
        /// </summary>
        /// <param name="psi">Process start info</param>
        /// <param name="id">Test ID</param>
        /// <param name="resultFile">Full .trx file path</param>
        /// <param name="settingsFile">Test settings file, ignored when it does not exist</param>
        internal void ConfigureRun(ProcessStartInfo psi, string id, string resultFile, string settingsFile)
        {
            string vsTestPath = MsTestHelper.FindVsTestPath();
            if (vsTestPath == null)
            {
                // No result file is produced, so the test fails with this output as its error message.
                psi.FileName = "cmd.exe";
                psi.Arguments = "/c echo vstest.console.exe was not found. Install Visual Studio or Build Tools with C++ testing tools to run native C++ tests.& exit 1";
                return;
            }

            psi.FileName = vsTestPath;
            psi.Arguments = string.Format(
                "\"{0}\" /Platform:{1} \"/TestCaseFilter:FullyQualifiedName={2}\" \"/logger:trx;LogFileName={3}\"",
                this.path,
                this.is64Bit ? "x64" : "x86",
                id.Replace(".", "::"),
                resultFile);

            if (File.Exists(settingsFile))
            {
                psi.Arguments += " \"/Settings:" + settingsFile + "\"";
            }
        }

        private static bool Is64BitImage(byte[] image, int optionalHeader)
        {
            return BitConverter.ToUInt16(image, optionalHeader) == 0x20B;
        }

        private static void AddAttribute(DiscoveredTestMember test, string name, string value)
        {
            if (name == null || value == null)
            {
                return;
            }

            switch (name)
            {
                case "Priority":
                    int priority;
                    if (int.TryParse(value, out priority))
                    {
                        test.Priority = priority;
                    }

                    break;
                case "Owner":
                    test.Owner = value;
                    break;
                case "Description":
                    test.Description = value.Replace("\r\n", "");
                    break;
                case "Ignore":
                    test.Ignore = value == "true";
                    break;
                default:
                    test.Properties[name] = value;
                    break;
            }
        }

        /// <summary>
        /// Read the null-terminated string whose pointer is stored at a file offset
        /// </summary>
        private string ReadString(int pointerOffset, Encoding encoding)
        {
            ulong address = this.is64Bit
                ? BitConverter.ToUInt64(this.image, pointerOffset)
                : BitConverter.ToUInt32(this.image, pointerOffset);
            if (address < this.imageBase)
            {
                return null;
            }

            ulong relativeAddress = address - this.imageBase;
            Section section = this.sections.FirstOrDefault(
                s => relativeAddress >= s.Address && relativeAddress < (ulong)s.Address + s.Size);
            if (section == null)
            {
                return null;
            }

            int start = (int)(relativeAddress - section.Address + section.FileOffset);
            int characterSize = encoding == Encoding.Unicode ? 2 : 1;
            int end = start;
            while (end + characterSize <= this.image.Length &&
                (this.image[end] != 0 || (characterSize == 2 && this.image[end + 1] != 0)))
            {
                end += characterSize;
            }

            return encoding.GetString(this.image, start, end - start);
        }

        private sealed class Section
        {
            public string Name;
            public uint Address;
            public uint Size;
            public uint FileOffset;
        }
    }
}
