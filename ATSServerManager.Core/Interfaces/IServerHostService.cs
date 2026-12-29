using ATSServerManager.Core.Models;

namespace ATSServerManager.Core.Interfaces
{
    public interface IServerHostService
    {
        ServerSnapshot GetSnapshot();
        
        Task<ServerOperationResult> StartServerAsync(CancellationToken cancellationToken = default);
        
        Task<ServerOperationResult> StopServerAsync(CancellationToken cancellationToken = default);
        
        Task<ServerOperationResult> RestartServerAsync(CancellationToken cancellationToken = default);
    }
}