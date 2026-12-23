using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using MBBSFMetricsDashboard.Models;
using MBBSFMetricsDashboard.Services;

namespace MBBSFMetricsDashboard.Controllers;

[Authorize(Roles = "Admin")]
[ResponseCache(Location = ResponseCacheLocation.None, NoStore = true)]
public class EditDataController(DashboardDataEditService data, IConfiguration configuration) : Controller
{
    [HttpGet]
    public async Task<IActionResult> Index(string dataset, int page = 1, int pageSize = 100,
        CancellationToken cancellationToken = default)
    {
        var model = await data.BuildAsync(dataset, page, pageSize, cancellationToken);
        if (model is null) return RedirectToAction("Dashboard", "Admin");
        return View(model);
    }

    // Phase 3: server-side paged read API (bounded payload).
    [HttpGet]
    public async Task<IActionResult> Page(string dataset, int page = 1, int pageSize = 100,
        CancellationToken cancellationToken = default)
    {
        var result = await data.GetPageAsync(dataset, page, pageSize, cancellationToken);
        if (result is null) return NotFound(new { success = false, generalError = "Unknown dataset." });
        return Ok(result);
    }

    [HttpPost]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> Save(EditDataViewModel model, CancellationToken cancellationToken)
    {
        if (!ModelState.IsValid) return InvalidModel(model);

        var result = await data.SaveAsync(model, cancellationToken);
        if (!result.Success)
        {
            if (result.IsConflict)
            {
                Response.StatusCode = StatusCodes.Status409Conflict;
                ModelState.AddModelError(string.Empty, result.GeneralError ?? "This dataset was changed by someone else.");
                return InvalidModel(model);
            }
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
    public async Task<IActionResult> SaveJson([FromBody] EditSaveRequest? request,
        CancellationToken cancellationToken)
    {
        if (request is null || request.Rows is null)
            return BadRequest(new { success = false, generalError = "The save request was not valid." });

        // Phase 4: explicit size guard (defense in depth; service also enforces).
        var maxSaveRows = Math.Clamp(configuration.GetValue("EditData:MaxSaveRows", 500), 1, 5000);
        if (request.Rows.Count > maxSaveRows)
            return StatusCode(StatusCodes.Status413PayloadTooLarge,
                new { success = false, generalError = $"Too many rows in one save ({request.Rows.Count}). Save at most {maxSaveRows} changed rows at a time." });

        if (!ModelState.IsValid)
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
            Page = request.Page,
            PageSize = request.PageSize,
            Version = request.Version,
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
            var payload = new
            {
                success = false,
                conflict = result.IsConflict,
                errors = result.Errors.Select(error => new
                {
                    error.RowIndex,
                    error.FieldIndex,
                    error.Message
                }),
                generalError = result.GeneralError
            };
            return result.IsConflict ? Conflict(payload) : BadRequest(payload);
        }

        return Ok(new
        {
            success = true,
            version = result.NewVersion,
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
        // Preserve paging/version as posted; rows/total come back as posted.
        return View("Index", model);
    }
}
