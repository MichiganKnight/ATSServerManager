using ATSServerManager.Core.Enums;

namespace ATSServerManager.Core.Models
{
    public sealed record ServerSnapshot
    {
        public ServerStatus Status { get; init; } = ServerStatus.Unknown;
        
        public int? ProcessId { get; init; }
        
        public string? SessionSearchId { get; init; }
        
        public DateTimeOffset? StartedAt { get; init; }

        public TimeSpan Uptime { get; init; }
        
        public double? CpuUsagePercent { get; init; }
        
        public long? MemoryUsageBytes { get; init; }
        
        public int? MaxPlayers { get; init; }
        
        public bool RestartRequired { get; init; }
        
        public string? LastError { get; init; }
        
        public IReadOnlyList<ConnectedPlayer> Players { get; init; } = [];
        
        public bool PlayerTrackingAvailable { get; init; }
        
        public int? PlayerCount => PlayerTrackingAvailable ? Players.Count : null;
    }
}