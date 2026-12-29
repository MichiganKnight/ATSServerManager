using System.Diagnostics;
using ATSServerManager.Core.Options;
using Microsoft.Extensions.Logging;
using Microsoft.Extensions.Options;

namespace ATSServerManager.Infrastructure.Processes
{
    public sealed class ServerProcessLocator(IOptions<AtsServerOptions> options, ILogger<ServerProcessLocator> logger)
    {
        public Process? FindRunningProcess()
        {
            string processName = Path.GetFileNameWithoutExtension(options.Value.ExecutablePath);
            
            string expectedPath = Path.GetFullPath(options.Value.ExecutablePath);
            
            Process[] processes = Process.GetProcessesByName(processName);

            Process? matchedProcess = null;

            foreach (Process process in processes)
            {
                try
                {
                    if (process.HasExited)
                    {
                        continue;
                    }

                    string? executablePath = process.MainModule?.FileName;

                    if (string.IsNullOrWhiteSpace(executablePath))
                    {
                        throw new InvalidOperationException($"Unable to inspect process {process.Id}.");
                    }

                    if (!string.Equals(Path.GetFullPath(executablePath), expectedPath, StringComparison.OrdinalIgnoreCase))
                    {
                        continue;
                    }

                    if (matchedProcess is not null)
                    {
                        throw new InvalidOperationException("Multiple matching ATS server processes were found.");
                    }

                    matchedProcess = process;
                }
                catch (Exception exception)
                {
                    logger.LogWarning(exception, "Unable to safely identify ATS server process.");

                    foreach (Process candidate in processes)
                    {
                        candidate.Dispose();
                    }

                    throw;
                }
            }

            foreach (Process process in processes)
            {
                if (process != matchedProcess)
                {
                    process.Dispose();
                }
            }
            
            return matchedProcess;
        }
    }
}