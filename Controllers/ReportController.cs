using Microsoft.AspNetCore.Mvc;
using SSRSReportManager.Services;

namespace SSRSReportManager.Controllers
{
    public class ReportController : Controller
    {
        private SSRSService service = new SSRSService();
        public IActionResult Parameters(string reportPath)
        {
            var parameters = service.GetReportParameters(reportPath);
            
            ViewBag.ReportPath = reportPath;
            return View(parameters);
        }
    }
}
