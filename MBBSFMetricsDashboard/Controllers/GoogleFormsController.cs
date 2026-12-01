using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using MBBSFMetricsDashboard.Models;
using MBBSFMetricsDashboard.Services;

namespace MBBSFMetricsDashboard.Controllers;

[Authorize(Roles = "Admin,User")]
[ResponseCache(Location = ResponseCacheLocation.None, NoStore = true)]
public sealed class GoogleFormsController(DashboardViewModelService dashboards) : Controller
{
    [HttpGet]
    public async Task<IActionResult> Filter(
        string? mentor,
        string? communicationMethod,
        int? frequency,
        CancellationToken cancellationToken)
    {
        if (!ModelState.IsValid || frequency < 0)
        {
            return BadRequest("Frequency must be a non-negative whole number.");
        }

        if (communicationMethod is not null &&
            !DashboardViewModelFactory.IsGoogleFormsCommunicationMethodSupported(communicationMethod))
        {
            return BadRequest("Unsupported communication method.");
        }

        var result = await dashboards.FilterGoogleFormsAsync(
            mentor,
            communicationMethod,
            frequency,
            cancellationToken);

        return Json(result);
    }
}
