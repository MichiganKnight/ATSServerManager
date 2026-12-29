using ATSServerManager.Core.Interfaces;
using ATSServerManager.Core.Models;
using ATSServerManager.Core.Options;
using Microsoft.Extensions.Options;

namespace ATSServerManager.Infrastructure.Services
{
    public sealed class ServerEnvironmentService(IOptions<AtsServerOptions> options) : IServerEnvironmentService
    {
        public IReadOnlyList<ServerPathStatus> GetPathStatuses()
        {
            return
            [
                CheckFile("Server Executable", options.Value.ExecutablePath),
                
                CheckDirectory("Install Directory", options.Value.InstallDirectory),
                CheckDirectory("Home Directory", options.Value.HomeDirectory),
                
                CheckFile("Server Configuration", options.Value.ConfigFilePath),
                CheckFile("Server Packages", options.Value.PackagesFilePath),
                CheckFile("Server Log", options.Value.LogFilePath),
                CheckFile("SteamCMD", options.Value.SteamCmdPath)
            ];
        }
        
        private static ServerPathStatus CheckFile(string name, string path)
        {
            return new ServerPathStatus(name, path, File.Exists(path));
        }

        private static ServerPathStatus CheckDirectory(string name, string path)
        {
            return new ServerPathStatus(name, path, Directory.Exists(path));
        }
    }
}