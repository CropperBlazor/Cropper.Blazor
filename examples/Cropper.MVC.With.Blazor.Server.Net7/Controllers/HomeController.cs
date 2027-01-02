using System.Diagnostics;
using Cropper.MVC.With.Blazor.Server.Net7.Models;
using Microsoft.AspNetCore.Mvc;

namespace Cropper.MVC.With.Blazor.Server.Net7.Controllers
{
    public class HomeController : Controller
    {
        public IActionResult Index()
        {
            return View();
        }

        [ResponseCache(Duration = 0, Location = ResponseCacheLocation.None, NoStore = true)]
        public IActionResult Error()
        {
            return View(new ErrorViewModel { RequestId = Activity.Current?.Id ?? HttpContext.TraceIdentifier });
        }
    }
}
