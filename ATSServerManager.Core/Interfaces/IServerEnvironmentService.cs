using ATSServerManager.Core.Models;

namespace ATSServerManager.Core.Interfaces
{
    public interface IServerEnvironmentService
    {
        IReadOnlyList<ServerPathStatus> GetPathStatuses();
    }
}