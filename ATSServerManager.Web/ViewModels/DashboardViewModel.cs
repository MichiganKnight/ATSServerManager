using ATSServerManager.Core.Models;

namespace ATSServerManager.Web.ViewModels
{
    public sealed class DashboardViewModel
    {
        public ServerSnapshot Server { get; init; } = new();
        
        public IReadOnlyList<ServerPathStatus> PathStatuses { get; init; } = [];
        
        public bool AllPathsValid => PathStatuses.Count > 0 && PathStatuses.All(path => path.Exists);
    }
}