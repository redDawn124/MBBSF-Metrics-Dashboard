using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using MBBSFMetricsDashboard.Models;
using MBBSFMetricsDashboard.Services;

namespace MBBSFMetricsDashboard.Controllers;

[Authorize(Roles = "Admin")]
[ResponseCache(Location = ResponseCacheLocation.None, NoStore = true)]
public class EditDataController(DashboardDataEditService data) : Controller
{
    [HttpGet]
    public async Task<IActionResult> Index(string dataset, CancellationToken cancellationToken)
    {
        var model = await data.BuildAsync(dataset, cancellationToken);
        if (model is null) return RedirectToAction("Dashboard", "Admin");
        return View(model);
    }

    [HttpPost]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> Save(EditDataViewModel model, CancellationToken cancellationToken)
    {
        if (!ModelState.IsValid) return InvalidModel(model);

        var result = await data.SaveAsync(model, cancellationToken);
        if (!result.Success)
        {
            foreach (var error in result.Errors)
                ModelState.AddModelError($"Rows[{error.RowIndex}].Fields[{error.FieldIndex}].Value", error.Message);
            if (result.GeneralError is not null) ModelState.AddModelError(string.Empty, result.GeneralError);
            return InvalidModel(model);
        }

        TempData["EditDataMessage"] = $"{model.DatasetName} data saved.";
        return RedirectToAction("Dashboard", "Admin", new { tab = model.DatasetId });
    }

    private IActionResult InvalidModel(EditDataViewModel model)
    {
        var shell = DashboardDataEditService.CreateShell(model.DatasetId);
        if (shell is null) return BadRequest("Unknown dataset.");

        model.DatasetName = shell.DatasetName;
        model.Columns = shell.Columns;
        return View("Index", model);
    }
}
