using ATSServerManager.Core.Interfaces;
using ATSServerManager.Core.Models;
using Microsoft.AspNetCore.Mvc;

[Route("api/server")]
[ApiController]
[ResponseCache(NoStore = true, Location = ResponseCacheLocation.None)]
public class ServerController(IServerHostService serverHostService) : ControllerBase
{
    [HttpGet("status")]
    public IActionResult Status()
    {
        return Ok(serverHostService.GetSnapshot());
    }

    [HttpPost("start")]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> Start()
    {
        ServerOperationResult result = await serverHostService.StartServerAsync();

        return OperationResponse(result);
    }

    [HttpPost("stop")]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> Stop()
    {
        ServerOperationResult result = await serverHostService.StopServerAsync();

        return OperationResponse(result);
    }

    [HttpPost("restart")]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> Restart()
    {
        ServerOperationResult result = await serverHostService.RestartServerAsync();

        return OperationResponse(result);
    }

    private IActionResult OperationResponse(ServerOperationResult result)
    {
        return result.Success ? Ok(result) : Conflict(result);
    }
}