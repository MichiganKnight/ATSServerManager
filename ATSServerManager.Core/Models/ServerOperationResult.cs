namespace ATSServerManager.Core.Models
{
    public sealed record ServerOperationResult(bool Success, string Message)
    {
        public static ServerOperationResult Succeeded(string message)
        {
            return new ServerOperationResult(true, message);
        }
        
        public static ServerOperationResult Failed(string message)
        {
            return new ServerOperationResult(false, message);
        }
    }
}