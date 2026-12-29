namespace ATSServerManager.Core.Models
{
    public sealed class ConnectedPlayer
    {
        public string Name { get; init; } = string.Empty;
        
        public string? SteamId { get; init; }
        
        public DateTimeOffset ConnectedAt { get; init; }
    }
}