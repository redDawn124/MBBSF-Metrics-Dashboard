using MBBSFMetricsDashboard.Services;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;

namespace MBBSFMetricsDashboard.Controllers;

[Authorize(Roles = "Admin,User")]
[ResponseCache(Location = ResponseCacheLocation.None, NoStore = true)]
public sealed class CognitoController(DashboardViewModelService dashboards) : Controller
{
    [HttpGet]
    public async Task<IActionResult> Schools(string? county, CancellationToken cancellationToken)
    {
        if (string.IsNullOrWhiteSpace(county) || !DashboardViewModelFactory.IsFloridaCountySupported(county))
        {
            return BadRequest("Select a valid Florida county.");
        }

        var schools = await dashboards.GetCognitoSchoolsAsync(county, cancellationToken);
        return Json(new { schools });
    }

    [HttpGet]
    public async Task<IActionResult> Filter(
        string? county,
        string? school,
        string? major,
        CancellationToken cancellationToken)
    {
        if (!string.IsNullOrWhiteSpace(county) && !DashboardViewModelFactory.IsFloridaCountySupported(county))
        {
            return BadRequest("Select a valid Florida county.");
        }

        var result = await dashboards.FilterCognitoAsync(county, school, major, cancellationToken);
        return Json(result);
    }
}
