//-------------------------------------------------------------------------------------------------
// <copyright file="ProcessHelper.cs" company="Microsoft" author="Bailin Wei">
//     Copyright (c) Microsoft Corporation. All rights reserved.
// </copyright>
//-------------------------------------------------------------------------------------------------

namespace TestRunner.Utilities
{
    using System;
    using System.Diagnostics;

    /// <summary>
    /// Process helper
    /// </summary>
    internal static class ProcessHelper
    {
        /// <summary>
        /// Kill a process together with the child processes it started
        /// </summary>
        /// <param name="process">Process to kill</param>
        internal static void KillProcessTree(Process process)
        {
            try
            {
                if (process.HasExited)
                {
                    return;
                }

                ProcessStartInfo psi = new ProcessStartInfo("taskkill", "/PID " + process.Id + " /T /F");
                psi.UseShellExecute = false;
                psi.CreateNoWindow = true;
                using (Process killer = Process.Start(psi))
                {
                    killer.WaitForExit(10000);
                }

                if (!process.HasExited)
                {
                    process.Kill();
                }
            }
            catch (InvalidOperationException)
            {
                // The process exited before it could be killed.
            }
        }
    }
}
