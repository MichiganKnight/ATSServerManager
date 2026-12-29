using System.Diagnostics;
using ATSServerManager.Core.Enums;
using ATSServerManager.Core.Interfaces;
using ATSServerManager.Core.Models;
using ATSServerManager.Core.Options;
using ATSServerManager.Infrastructure.Processes;
using Microsoft.Extensions.Hosting;
using Microsoft.Extensions.Logging;
using Microsoft.Extensions.Options;

namespace ATSServerManager.Infrastructure.Services
{
    public sealed class ServerHostService(IOptions<AtsServerOptions> options, ServerProcessLocator processLocator, ILogger<ServerHostService> logger) : BackgroundService, IServerHostService
    {
        private readonly SemaphoreSlim _operationLock = new(1, 1);

        private Process? _process;

        private volatile ServerSnapshot _snapshot = new();

        public ServerSnapshot GetSnapshot()
        {
            ServerSnapshot snapshot = _snapshot;

            return snapshot with
            {
                Uptime = snapshot.StartedAt.HasValue ? DateTimeOffset.Now - snapshot.StartedAt.Value : TimeSpan.Zero
            };
        }
        
        protected override async Task ExecuteAsync(CancellationToken stoppingToken)
        {
            logger.LogInformation("ATS server monitoring service started.");

            using PeriodicTimer timer = new(TimeSpan.FromSeconds(Math.Max(1, options.Value.MonitoringIntervalSeconds)));

            try
            {
                await MonitorServerAsync(stoppingToken);

                while (await timer.WaitForNextTickAsync(stoppingToken))
                {
                    await MonitorServerAsync(stoppingToken);
                }
            }
            catch (OperationCanceledException) when (stoppingToken.IsCancellationRequested)
            {
                // Application is shutting down.
            }
            finally
            {
                _process?.Dispose();
                _process = null;
                
                logger.LogInformation("ATS server monitoring service stopped.");
            }
        }

        private async Task MonitorServerAsync(CancellationToken cancellationToken)
        {
            await _operationLock.WaitAsync(cancellationToken);

            try
            {
                RefreshProcessState();
            }
            catch (Exception exception)
            {
                SetError(exception);
            }
            finally
            {
                _operationLock.Release();
            }
        }

        private void RefreshProcessState()
        {
            if (_process is not null)
            {
                if (!_process.HasExited)
                {
                    if (_snapshot.Status != ServerStatus.Running)
                    {
                        AttachProcess(_process);
                    }
                    
                    return;
                }
                
                int exitCode = _process.ExitCode;
                
                logger.LogWarning("ATS server exited unexpectedly with code {ExitCode}.", exitCode);

                ReleaseProcess();

                _snapshot = new ServerSnapshot
                {
                    Status = ServerStatus.Crashed,
                    LastError = $"Server exited unexpectedly (code {exitCode})."
                };
            }
            
            Process? existingProcess = processLocator.FindRunningProcess();

            if (existingProcess is not null)
            {
                AttachProcess(existingProcess);
                
                return;
            }

            if (_snapshot.Status is ServerStatus.Unknown or ServerStatus.Error)
            {
                _snapshot = new ServerSnapshot
                {
                    Status = ServerStatus.Stopped
                };
            }
        }

        private void AttachProcess(Process process)
        {
            _process = process;
            
            _snapshot = _snapshot with
            {
                Status = ServerStatus.Running,
                ProcessId = process.Id,
                StartedAt = new DateTimeOffset(process.StartTime),
                LastError = null
            };
            
            logger.LogInformation("Monitoring ATS server process {ProcessId}.", process.Id);
        }

        public async Task<ServerOperationResult> StartServerAsync(CancellationToken cancellationToken = default)
        {
            await _operationLock.WaitAsync(cancellationToken);

            try
            {
                return await StartInternalAsync();
            }
            catch (Exception exception)
            {
                SetError(exception);

                return ServerOperationResult.Failed(exception.Message);
            }
            finally
            {
                _operationLock.Release();
            }
        }

        public async Task<ServerOperationResult> StopServerAsync(CancellationToken cancellationToken = default)
        {
            await _operationLock.WaitAsync(cancellationToken);

            try
            {
                return await StopInternalAsync();
            }
            catch (Exception exception)
            {
                SetError(exception);

                return ServerOperationResult.Failed(exception.Message);
            }
            finally
            {
                _operationLock.Release();
            }
        }

        public async Task<ServerOperationResult> RestartServerAsync(CancellationToken cancellationToken = default)
        {
            await _operationLock.WaitAsync(cancellationToken);

            try
            {
                RefreshProcessState();

                if (_process is null)
                {
                    return ServerOperationResult.Failed("The server is not currently running.");
                }

                _snapshot = _snapshot with
                {
                    Status = ServerStatus.Restarting
                };

                ServerOperationResult stopResult = await StopInternalAsync(true);

                if (!stopResult.Success)
                {
                    return stopResult;
                }

                return await StartInternalAsync();
            }
            catch (Exception exception)
            {
                SetError(exception);

                return ServerOperationResult.Failed(exception.Message);
            }
            finally
            {
                _operationLock.Release();
            }
        }

        private async Task<ServerOperationResult> StartInternalAsync()
        {
            RefreshProcessState();

            if (_process is not null)
            {
                return ServerOperationResult.Failed("The ATS server is already running.");
            }

            ValidateServerPaths();

            _snapshot = new ServerSnapshot()
            {
                Status = ServerStatus.Starting
            };

            ProcessStartInfo startInfo = new()
            {
                FileName = options.Value.ExecutablePath,

                WorkingDirectory = Path.GetDirectoryName(options.Value.ExecutablePath)!,

                UseShellExecute = false,

                CreateNoWindow = true
            };
            
            startInfo.ArgumentList.Add("-homedir");
            startInfo.ArgumentList.Add(options.Value.HomeDirectory);
            
            Process process = Process.Start(startInfo) ?? throw new InvalidOperationException("Failed to launch the ATS server.");
            
            _process = process;

            _snapshot = _snapshot with
            {
                ProcessId = process.Id,
                StartedAt = new DateTimeOffset(process.StartTime)
            };
            
            logger.LogInformation("ATS server process {ProcessId} launched.", process.Id);

            await Task.Delay(TimeSpan.FromSeconds(2));

            if (process.HasExited)
            {
                int exitCode = process.ExitCode;

                ReleaseProcess();

                _snapshot = new ServerSnapshot
                {
                    Status = ServerStatus.Crashed,
                    LastError = $"Server exited with code {exitCode}."
                };
                
                return ServerOperationResult.Failed($"Server failed to start. Exit code: {exitCode}.");
            }
            
            AttachProcess(process);
            
            return ServerOperationResult.Succeeded("ATS server process started successfully.");
        }

        private async Task<ServerOperationResult> StopInternalAsync(bool restarting = false)
        {
            RefreshProcessState();

            if (_process is null)
            {
                _snapshot = new ServerSnapshot
                {
                    Status = ServerStatus.Stopped
                };
                
                return ServerOperationResult.Succeeded("The ATS server is already stopped.");
            }

            _snapshot = _snapshot with
            {
                Status = restarting ? ServerStatus.Restarting : ServerStatus.Stopping
            };
            
            Process process = _process;
            
            logger.LogInformation("Stopping ATS server process {ProcessId}.", process.Id);

            if (!process.HasExited)
            {
                bool closeRequested = process.CloseMainWindow();

                if (closeRequested)
                {
                    using CancellationTokenSource shutdownTimeout = new(TimeSpan.FromSeconds(1, Math.Max(1, options.Value.ShutdownTimeoutSeconds)));

                    try
                    {
                        await process.WaitForExitAsync(shutdownTimeout.Token);
                    }
                    catch (OperationCanceledException)
                    {
                        logger.LogWarning("Graceful shutdown timed out.");
                    }
                }

                if (!process.HasExited)
                {
                    logger.LogWarning("Graceful shutdown unavailable. Terminating ATS server.");
                    
                    process.Kill();

                    using CancellationTokenSource killTimeout = new(TimeSpan.FromSeconds(10));
                    
                    await process.WaitForExitAsync(killTimeout.Token);
                }
            }

            ReleaseProcess();

            _snapshot = new ServerSnapshot
            {
                Status = restarting ? ServerStatus.Restarting : ServerStatus.Stopped
            };
            
            return ServerOperationResult.Succeeded("ATS server stopped successfully.");
        }

        private void ValidateServerPaths()
        {
            if (!File.Exists(options.Value.ExecutablePath))
            {
                throw new FileNotFoundException("ATS server executable was not found.", options.Value.ExecutablePath);
            }

            if (!Directory.Exists(options.Value.HomeDirectory))
            {
                throw new DirectoryNotFoundException($"Server home directory was not found: {options.Value.HomeDirectory}");
            }

            if (!File.Exists(options.Value.ConfigFilePath))
            {
                throw new FileNotFoundException("Server configuration file was not found.", options.Value.ConfigFilePath);
            }

            if (!File.Exists(options.Value.PackagesFilePath))
            {
                throw new FileNotFoundException("Server packages file was not found.", options.Value.PackagesFilePath);
            }
        }

        private void ReleaseProcess()
        {
            _process?.Dispose();
            _process = null;
        }

        private void SetError(Exception exception)
        {
            logger.LogError(exception, "An ATS server management error occurred.");

            _snapshot = _snapshot with
            {
                Status = ServerStatus.Error,
                LastError = exception.Message
            };
        }
    }
}