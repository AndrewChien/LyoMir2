using MirClient.Platform;
using MirClient.Core.Diagnostics;

namespace MirClient
{
    internal static class Program
    {
        /// <summary>
        ///  The main entry point for the application.
        /// </summary>
        [STAThread]
        static void Main(string[] args)
        {
            // To customize application configuration such as set high DPI settings or default font,
            // see https://aka.ms/applicationconfiguration.
            ApplicationConfiguration.Initialize();
            Core.Diagnostics.MirCrashLog.InstallFromEnvironment();
            MirErrorLog.InstallFromEnvironment();

            Application.ThreadException += (_, e) =>
            {
                if (e.Exception != null)
                    MirErrorLog.WriteException("ThreadException", e.Exception);
            };

            WindowsFirewall.TryAddApplicationToFirewall("MirClient", Environment.ProcessPath ?? string.Empty);
            Application.Run(new Main(args));
        }
    }
}
