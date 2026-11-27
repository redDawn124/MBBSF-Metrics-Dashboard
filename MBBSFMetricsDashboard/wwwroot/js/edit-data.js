(function () {
    "use strict";

    var form = document.getElementById("edit-data-form");
    if (!form || !window.bootstrap) return;

    var rowsBody = document.getElementById("edit-data-rows");
    var template = document.getElementById("edit-row-template");
    var addModalElement = document.getElementById("addDataModal");
    var deleteModalElement = document.getElementById("deleteRowModal");
    var exitModalElement = document.getElementById("exitConfirmModal");
    var addFields = Array.prototype.slice.call(document.querySelectorAll("[data-add-field]"));
    var nextRowIndex = parseInt(form.dataset.nextRowIndex || "0", 10);
    var pendingDeleteRow = null;
    var pendingExitHref = null;
    var dirty = false;

    function show(element) {
        window.bootstrap.Modal.getOrCreateInstance(element).show();
    }

    function hide(element) {
        window.bootstrap.Modal.getOrCreateInstance(element).hide();
    }

    function markDirty() {
        dirty = true;
    }

    form.addEventListener("input", markDirty);
    form.addEventListener("change", markDirty);
    form.addEventListener("submit", function () {
        dirty = false;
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

    // Exit: warn when staged changes would be discarded.
    document.querySelectorAll("[data-exit-link]").forEach(function (link) {
        link.addEventListener("click", function (event) {
            if (!dirty) return;
            event.preventDefault();
            pendingExitHref = link.href;
            show(exitModalElement);
        });
    });

    document.getElementById("exit-confirm").addEventListener("click", function () {
        dirty = false;
        if (pendingExitHref) window.location.href = pendingExitHref;
    });
})();
