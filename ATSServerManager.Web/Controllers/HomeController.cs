using System.Diagnostics;
using ATSServerManager.Core.Interfaces;
using ATSServerManager.Web.Models;
using ATSServerManager.Web.ViewModels;
using Microsoft.AspNetCore.Mvc;

namespace ATSServerManager.Web.Controllers
{
    public class HomeController(IServerEnvironmentService environmentService) : Controller
    {
        public IActionResult Index()
        {
            DashboardViewModel model = new DashboardViewModel
            {
                PathStatuses = environmentService.GetPathStatuses()
            };

            return View(model);
        }

        [ResponseCache(Duration = 0, Location = ResponseCacheLocation.None, NoStore = true)]
        public IActionResult Error()
        {
            return View(new ErrorViewModel
            {
                RequestId = Activity.Current?.Id ?? HttpContext.TraceIdentifier
            });
        }
    }
}