using MBBSFMetricsDashboard.Services;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;

namespace MBBSFMetricsDashboard.Controllers;

[Authorize(Roles = "Admin,User")]
[ResponseCache(Location = ResponseCacheLocation.None, NoStore = true)]
public sealed class CourseraController(DashboardViewModelService dashboards) : Controller
{
    [HttpGet]
    public async Task<IActionResult> Filter(
        string? course,
        string? courseraSort,
        CancellationToken cancellationToken)
    {
        if (string.IsNullOrWhiteSpace(course))
        {
            return BadRequest("Select a course before applying filters.");
        }

        if (courseraSort is not null && !DashboardViewModelFactory.IsCourseraSortSupported(courseraSort))
        {
            return BadRequest("Unsupported Coursera sort option.");
        }

        var result = await dashboards.FilterCourseraAsync(course, courseraSort, cancellationToken);
        if (result is null)
        {
            return BadRequest("The selected course is not available.");
        }

        return Json(result);
    }
}
