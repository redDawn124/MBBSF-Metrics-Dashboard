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
        return Redirect(DashboardUrl(model.DatasetId));
    }

    // JSON save path used by the edit page. It receives only changed rows,
    // so the request no longer grows with the size of the dataset.
    [HttpPost]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> SaveJson([FromBody] EditSaveRequest request,
        CancellationToken cancellationToken)
    {
        if (!ModelState.IsValid || request is null || request.Rows is null)
            return BadRequest(new { success = false, generalError = "The save request was not valid." });

        var shell = DashboardDataEditService.CreateShell(request.DatasetId);
        if (shell is null)
            return BadRequest(new { success = false, generalError = "Unknown dataset." });

        var model = new EditDataViewModel
        {
            DatasetId = request.DatasetId,
            DatasetName = shell.DatasetName,
            StateSource = shell.StateSource,
            Columns = shell.Columns,
            TracksDirtyRows = true,
            Rows = request.Rows.Where(row => row is not null).Select(row => new EditableRowViewModel
            {
                Key = row.Key,
                DatabaseId = row.DatabaseId,
                IsDeleted = row.IsDeleted,
                IsDirty = true,
                Fields = shell.Columns.Select((column, index) => new EditableFieldViewModel
                {
                    Name = column.Name,
                    Value = row.Values is not null && index < row.Values.Count
                        ? row.Values[index]
                        : string.Empty
                }).ToList()
            }).ToList()
        };

        var result = await data.SaveAsync(model, cancellationToken);
        if (!result.Success)
        {
            return BadRequest(new
            {
                success = false,
                errors = result.Errors.Select(error => new
                {
                    error.RowIndex,
                    error.FieldIndex,
                    error.Message
                }),
                generalError = result.GeneralError
            });
        }

        return Ok(new
        {
            success = true,
            redirectUrl = DashboardUrl(model.DatasetId)
        });
    }

    private string DashboardUrl(string datasetId) =>
        Url.Action("Dashboard", "Admin", new { activeTab = datasetId, restoreFilters = "1" })
        ?? "/Admin/Dashboard";

    private IActionResult InvalidModel(EditDataViewModel model)
    {
        var shell = DashboardDataEditService.CreateShell(model.DatasetId);
        if (shell is null) return BadRequest("Unknown dataset.");

        model.DatasetName = shell.DatasetName;
        model.Columns = shell.Columns;
        return View("Index", model);
    }
}
