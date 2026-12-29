using ATSServerManager.Core.Enums;

namespace ATSServerManager.Core.Models
{
    public sealed class ServerLogEntry
    {
        public DateTimeOffset Timestamp { get; init; } = DateTimeOffset.Now;
        
        public ServerLogSource Source { get; init; }
        
        public string Message { get; init; } = string.Empty;
    }
}