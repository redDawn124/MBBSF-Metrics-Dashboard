(function () {
    "use strict";

    var form = document.getElementById("edit-data-form");
    if (!form || !window.bootstrap) return;

    var rowsBody = document.getElementById("edit-data-rows");
    var template = document.getElementById("edit-row-template");
    var addModalElement = document.getElementById("addDataModal");
    var deleteModalElement = document.getElementById("deleteRowModal");
    var exitModalElement = document.getElementById("exitConfirmModal");
    var generalError = document.getElementById("edit-data-general-error");
    var tracksDirtyInput = document.getElementById("tracks-dirty-rows");
    var addFields = Array.prototype.slice.call(document.querySelectorAll("[data-add-field]"));
    var nextRowIndex = parseInt(form.dataset.nextRowIndex || "0", 10);
    var pendingDeleteRow = null;
    var pendingExitHref = null;
    var dirty = false;

    // Tell the server that per-row IsDirty markers can be trusted for this
    // page, so untouched rows can be skipped on save.
    if (tracksDirtyInput) tracksDirtyInput.value = "true";

    function show(element) {
        window.bootstrap.Modal.getOrCreateInstance(element).show();
    }

    function hide(element) {
        window.bootstrap.Modal.getOrCreateInstance(element).hide();
    }

    function markDirty() {
        dirty = true;
    }

    function markRowDirty(row) {
        if (!row) return;
        row.dataset.dirty = "true";
        var input = row.querySelector(".edit-row-dirty-input");
        if (input) input.value = "true";
    }

    function submitButtons() {
        return Array.prototype.slice.call(document.querySelectorAll('button[type="submit"]'))
            .filter(function (button) { return button.form === form; });
    }

    function setSubmitting(value) {
        submitButtons().forEach(function (button) {
            button.disabled = value;
        });
    }

    form.addEventListener("input", function (event) {
        markDirty();
        markRowDirty(event.target.closest(".edit-data-row"));
    });
    form.addEventListener("change", function (event) {
        markDirty();
        markRowDirty(event.target.closest(".edit-data-row"));
    });
    form.addEventListener("submit", function (event) {
        event.preventDefault();
        submitJson();
    });
    window.addEventListener("beforeunload", function (event) {
        if (!dirty) return;
        event.preventDefault();
        event.returnValue = "";
    });

    // Add Data: the modal only stages a row in the table; Save writes to the database.
    document.querySelector("[data-add-row-open]").addEventListener("click", function () {
        addFields.forEach(function (input) {
            input.value = "";
            input.classList.remove("is-invalid");
            var feedback = document.querySelector("[data-add-feedback='" + input.dataset.addField + "']");
            if (feedback) feedback.textContent = "";
        });
        show(addModalElement);
    });

    function validateAddFields() {
        var valid = true;
        addFields.forEach(function (input) {
            var label = input.dataset.label || "Value";
            var value = input.value.trim();
            var required = (input.dataset.required || "").toLowerCase() === "true";
            var message = "";

            if (!value && required) {
                message = label + " is required.";
            } else if (value && (input.dataset.kind === "Text" || input.dataset.kind === "Textarea")) {
                var maxLength = parseInt(input.dataset.maxLength || "0", 10);
                if (maxLength && value.length > maxLength) {
                    message = label + " must be " + maxLength + " characters or fewer.";
                }
            } else if (value && input.dataset.kind === "Number") {
                var number = Number(value);
                var min = input.dataset.numberMin ? Number(input.dataset.numberMin) : null;
                var max = input.dataset.numberMax ? Number(input.dataset.numberMax) : null;
                if (!Number.isFinite(number)) {
                    message = label + " must be a number.";
                } else if (min !== null && number < min || max !== null && number > max) {
                    message = min !== null && max !== null
                        ? label + " must be between " + min + " and " + max + "."
                        : label + " must be " + (min !== null ? min + " or more" : max + " or fewer") + ".";
                }
            }

            input.classList.toggle("is-invalid", Boolean(message));
            var feedback = document.querySelector("[data-add-feedback='" + input.dataset.addField + "']");
            if (feedback) feedback.textContent = message;
            if (message) valid = false;
        });
        return valid;
    }

    document.getElementById("add-data-confirm").addEventListener("click", function () {
        if (!validateAddFields()) return;

        var index = nextRowIndex++;
        var html = template.innerHTML
            .split("__ROW_INDEX__").join(String(index))
            .split("__ROW_KEY__").join(crypto.randomUUID());

        rowsBody.insertAdjacentHTML("beforeend", html);
        var row = rowsBody.lastElementChild;
        addFields.forEach(function (input) {
            var target = row.querySelector("[data-new-value='" + input.dataset.addField + "']");
            if (target) target.value = input.value.trim();
        });

        markRowDirty(row);
        markDirty();
        hide(addModalElement);
        row.scrollIntoView({ block: "nearest" });
    });

    // Delete: confirm first, then mark the row for deletion on Save.
    rowsBody.addEventListener("click", function (event) {
        var button = event.target.closest("[data-delete-row]");
        if (!button) return;
        pendingDeleteRow = button.closest(".edit-data-row");
        show(deleteModalElement);
    });

    document.getElementById("delete-row-confirm").addEventListener("click", function () {
        if (pendingDeleteRow) {
            var deletedInput = pendingDeleteRow.querySelector(".edit-row-deleted-input");
            if (deletedInput) deletedInput.value = "true";
            pendingDeleteRow.classList.add("d-none");
            markDirty();
        }
        pendingDeleteRow = null;
        hide(deleteModalElement);
    });

    // Exit / page navigation: warn when staged changes would be discarded.
    function guardedNavigate(href) {
        if (!href) return;
        if (!dirty) { window.location.href = href; return; }
        pendingExitHref = href;
        show(exitModalElement);
    }

    document.querySelectorAll("[data-exit-link]").forEach(function (link) {
        link.addEventListener("click", function (event) {
            if (!dirty) return;
            event.preventDefault();
            pendingExitHref = link.href;
            show(exitModalElement);
        });
    });

    document.querySelectorAll("[data-page-link]").forEach(function (link) {
        link.addEventListener("click", function (event) {
            var href = link.getAttribute("href");
            if (!href || link.closest(".disabled")) { event.preventDefault(); return; }
            if (!dirty) return;
            event.preventDefault();
            guardedNavigate(href);
        });
    });

    document.getElementById("exit-confirm").addEventListener("click", function () {
        dirty = false;
        if (pendingExitHref) window.location.href = pendingExitHref;
    });

    // Collect only the rows that actually changed, plus new and deleted rows.
    function collectRows() {
        var elements = [];
        var rows = [];
        var rowElements = Array.prototype.slice.call(rowsBody.querySelectorAll(".edit-data-row"));

        rowElements.forEach(function (row) {
            var keyInput = row.querySelector('input[name$=".Key"]');
            var idInput = row.querySelector('input[name$=".DatabaseId"]');
            var deletedInput = row.querySelector(".edit-row-deleted-input");
            var dirtyInput = row.querySelector(".edit-row-dirty-input");

            var databaseId = idInput ? parseInt(idInput.value || "0", 10) : 0;
            var isDeleted = deletedInput ? deletedInput.value === "true" : false;
            var isDirty = dirtyInput ? dirtyInput.value === "true" : false;

            if (!isDeleted && databaseId > 0 && !isDirty) return;

            // Deleted rows only need their id; their field values are ignored.
            var values = isDeleted ? [] : Array.prototype.slice.call(row.querySelectorAll("[data-value-index]"))
                .sort(function (a, b) {
                    return Number(a.dataset.valueIndex) - Number(b.dataset.valueIndex);
                })
                .map(function (input) { return input.value; });

            rows.push({
                key: keyInput ? keyInput.value : "",
                databaseId: databaseId,
                isDeleted: isDeleted,
                values: values
            });
            elements.push(row);
        });

        return { rows: rows, elements: elements };
    }

    function clearErrors() {
        if (generalError) generalError.textContent = "";
        form.querySelectorAll(".edit-data-field-error").forEach(function (span) {
            span.textContent = "";
        });
    }

    function showErrors(result, elements) {
        clearErrors();
        var general = result && (result.generalError || result.GeneralError);
        if (general && generalError) generalError.textContent = general;

        var errors = (result && (result.errors || result.Errors)) || [];
        errors.forEach(function (error) {
            var rowIndex = error.rowIndex !== undefined ? error.rowIndex : error.RowIndex;
            var fieldIndex = error.fieldIndex !== undefined ? error.fieldIndex : error.FieldIndex;
            var message = error.message !== undefined ? error.message : error.Message;
            var row = elements[rowIndex];
            if (!row) return;
            var span = row.querySelector('[data-error-index="' + fieldIndex + '"]');
            if (span) span.textContent = message;
        });
    }

    function submitJson() {
        clearErrors();
        var collected = collectRows();
        var url = form.dataset.saveUrl;

        // No fetch support: fall back to the normal form POST. The server will
        // apply every row on this page because it still honors the TracksDirtyRows marker.
        if (!url || !window.fetch) {
            form.submit();
            return;
        }

        var token = form.querySelector('input[name="__RequestVerificationToken"]');
        var headers = { "Content-Type": "application/json" };
        if (token) headers["RequestVerificationToken"] = token.value;

        var datasetInput = form.querySelector('input[name="DatasetId"]');
        var datasetId = datasetInput ? datasetInput.value : "";
        var page = parseInt((document.getElementById("edit-data-page") || {}).value || "1", 10);
        var pageSize = parseInt((document.getElementById("edit-data-page-size") || {}).value || "100", 10);
        var version = parseInt((document.getElementById("edit-data-version") || {}).value || "0", 10);

        setSubmitting(true);

        fetch(url, {
            method: "POST",
            headers: headers,
            credentials: "same-origin",
            body: JSON.stringify({
                datasetId: datasetId,
                page: page,
                pageSize: pageSize,
                version: version,
                rows: collected.rows
            })
        }).then(function (response) {
            if (response.redirected) {
                window.location.href = response.url;
                return null;
            }
            return response.text().then(function (text) {
                var data = {};
                if (text) {
                    try { data = JSON.parse(text); } catch (error) { data = {}; }
                }
                return { ok: response.ok, status: response.status, data: data };
            });
        }).then(function (result) {
            if (!result) return;

            if (result.ok && result.data && result.data.success) {
                dirty = false;
                window.location.href = result.data.redirectUrl ||
                    form.dataset.dashboardUrl ||
                    ("/Admin/Dashboard?activeTab=" + encodeURIComponent(datasetId) + "&restoreFilters=1");
                return;
            }

            setSubmitting(false);
            showErrors(result.data, collected.elements);
            if (generalError && !generalError.textContent) {
                if (result.status === 409 || (result.data && result.data.conflict)) {
                    generalError.textContent = "This dataset changed since you loaded it. Reload the page, then re-apply your changes.";
                } else if (result.status === 413) {
                    generalError.textContent = "The save is too large. Save fewer changed rows at a time.";
                } else {
                    generalError.textContent = "The data could not be saved. Review the highlighted fields and try again.";
                }
            }
        }).catch(function () {
            setSubmitting(false);
            if (generalError) {
                generalError.textContent = "Could not save changes. Check your connection and try again.";
            }
        });
    }
})();
