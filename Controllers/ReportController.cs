using Microsoft.AspNetCore.Mvc;
using SSRSReportManager.Models;
using SSRSReportManager.Services;

namespace SSRSReportManager.Controllers;

public class ReportController : Controller
{
    private SSRSService _ssrsService = new SSRSService();
    private SnapshotService _snapshotService =
        new SnapshotService();

    // GET — show parameter form
    public IActionResult Parameters(string reportPath)
    {
        var parameters = _ssrsService
            .GetReportParameters(reportPath);

        ViewBag.ReportPath = reportPath;
        return View(parameters);
    }

    // POST — handle form submission
    [HttpPost]
    public IActionResult RunReport(
        string reportPath,
        IFormCollection form)
    {
        if (string.IsNullOrEmpty(reportPath))
            return BadRequest("Report path is required");

        // Get parameter definitions
        var parameters = _ssrsService
            .GetReportParameters(reportPath);

        // Map form values onto parameters
        foreach (var param in parameters)
        {
            if (param.IsMultiValue)
            {
                param.SelectedValues = form[param.Name]
                    .ToList();
            }
            else
            {
                param.DefaultValue = form[param.Name];
            }
        }

        // Check database for matching snapshot
        var snapshots = _ssrsService
            .GetSnapshotsFromDb(reportPath);
        var matchingSnapshot = _snapshotService
            .FindMatchingSnapshot(snapshots, parameters);

        string reportHtml;

        if (matchingSnapshot != null)
        {
            // Snapshot found — load it
            reportHtml = _ssrsService.RenderReport(
                reportPath, parameters,
                matchingSnapshot.HistoryId);
            ViewBag.IsSnapshot = true;
            ViewBag.Message = "⚡ Loaded from snapshot";
            ViewBag.DebugHistoryId = matchingSnapshot.HistoryId;
            ViewBag.DebugResponse = "Matched existing snapshot";
            ViewBag.DebugSaved = "N/A - used existing snapshot";
        }
        else
        {
            // Run live first
            reportHtml = _ssrsService.RenderReport(
                reportPath, parameters);

            // Create snapshot in SSRS
            string historyId = _ssrsService
                .CreateSnapshot(reportPath);
            string rawResponse = _ssrsService
                .GetLastSnapshotResponse();

            ViewBag.DebugHistoryId = historyId ?? "NULL";
            ViewBag.DebugResponse = rawResponse;

            // Save to DB if snapshot created successfully
            if (!string.IsNullOrEmpty(historyId))
            {
                try
                {
                    _ssrsService.SaveSnapshotParameters(
                        reportPath, historyId, parameters);
                    ViewBag.DebugSaved = "Saved to DB ✅";
                }
                catch (Exception ex)
                {
                    ViewBag.DebugSaved =
                        $"Save failed: {ex.Message}";
                }
            }
            else
            {
                ViewBag.DebugSaved = "HistoryId was null ❌";
            }

            ViewBag.IsSnapshot = false;
            ViewBag.Message = "🔄 Running live report";
        }

        ViewBag.ReportHtml = reportHtml;
        ViewBag.ReportPath = reportPath;

        return View(parameters);
    }

    private string BuildReportUrl(
        string reportPath,
        List<ParameterModel> parameters,
        SnapshotModel? snapshot)
    {
        string encodedPath = reportPath
            .TrimStart('/')
            .Replace(" ", "%20");

        string url = "http://localhost/ReportServer?/" +
            encodedPath +
            "&rs:Command=Render&rs:Format=HTML4.0";

        if (snapshot != null)
        {
            url += "&rs:Snapshot=" + snapshot.HistoryId;
        }
        else
        {
            foreach (var param in parameters)
            {
                if (param.IsMultiValue)
                {
                    foreach (var val in param.SelectedValues)
                    {
                        url += $"&{param.Name}=" +
                            Uri.EscapeDataString(val);
                    }
                }
                else if (!string.IsNullOrEmpty(
                    param.DefaultValue))
                {
                    url += $"&{param.Name}=" +
                        Uri.EscapeDataString(
                            param.DefaultValue);
                }
            }
        }

        return url;
    }
}