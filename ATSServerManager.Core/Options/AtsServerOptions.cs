namespace ATSServerManager.Core.Options
{
    public sealed class AtsServerOptions
    {
        public const string SectionName = "AtsServer";
        
        public string ExecutablePath { get; set; } = string.Empty;
        public string InstallDirectory { get; set; } = string.Empty;
        public string HomeDirectory { get; set; } = string.Empty;
        
        public string ConfigFilePath { get; set; } = string.Empty;
        public string PackagesFilePath { get; set; } = string.Empty;
        public string LogFilePath { get; set; } = string.Empty;
        
        public string SteamCmdPath { get; set; } = string.Empty;
        public int SteamAppId { get; set; } = 2239530;
        
        public int MonitoringIntervalSeconds { get; set; } = 2;
        public int MaxBufferedLogEntries { get; set; } = 2000;
        public int ShutdownTimeoutSeconds { get; set; } = 15;
        
        public bool AutoStart { get; set; }
        public bool AutoRestart { get; set; }
    }
}