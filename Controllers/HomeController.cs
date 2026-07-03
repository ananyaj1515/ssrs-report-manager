using Microsoft.AspNetCore.Mvc;
using SSRSReportManager.Models;
using SSRSReportManager.Services;
using System.Diagnostics;

namespace SSRSReportManager.Controllers
{
    public class HomeController : Controller
    {
        private SSRSService service = new SSRSService();
        public IActionResult Index()
        {
           var reports = service.GetReports();
            return View(reports);
        }

        public IActionResult Privacy()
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
