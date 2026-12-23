(function () {
    "use strict";

    function setError(form, message) {
        var error = form.querySelector("[data-cognito-error]");
        if (error) {
            error.textContent = message;
            error.hidden = !message;
        }
    }

    function updateSummary(pane, summary) {
        var panel = pane.querySelector("[data-dashboard-summary]");
        if (!panel) return;

        var emptyMessage = panel.querySelector("[data-summary-empty-message]");
        var content = panel.querySelector("[data-summary-content]");
        emptyMessage.hidden = summary.hasData;
        content.hidden = !summary.hasData;
        if (!summary.hasData) return;

        panel.querySelector("[data-summary-overview]").textContent = summary.overview;
        [
            ["[data-summary-key-metrics]", summary.keyMetrics],
            ["[data-summary-trends]", summary.trends]
        ].forEach(function (entry) {
            var list = panel.querySelector(entry[0]);
            list.replaceChildren();
            entry[1].forEach(function (text) {
                var item = document.createElement("li");
                item.textContent = text;
                list.appendChild(item);
            });
        });
    }

    function renderTable(pane, table, hasResults) {
        var shell = pane.querySelector("[data-cognito-table]");
        if (!shell) {
            return;
        }

        shell.replaceChildren();
        shell.classList.toggle("metrics-empty", !hasResults);
        if (!hasResults) {
            var message = document.createElement("p");
            message.className = "text-body-secondary small mb-0";
            message.textContent = "No matching applicants found.";
            shell.appendChild(message);
            return;
        }

        var scroll = document.createElement("div");
        scroll.className = "metrics-table-scroll";
        var tableElement = document.createElement("table");
        tableElement.className = "table table-sm table-striped align-middle mb-0";
        var head = document.createElement("thead");
        var headerRow = document.createElement("tr");
        table.columns.forEach(function (column) {
            var header = document.createElement("th");
            header.scope = "col";
            header.textContent = column;
            headerRow.appendChild(header);
        });
        head.appendChild(headerRow);
        tableElement.appendChild(head);

        var body = document.createElement("tbody");
        table.rows.forEach(function (row) {
            var dataRow = document.createElement("tr");
            row.forEach(function (value) {
                var cell = document.createElement("td");
                cell.textContent = value;
                dataRow.appendChild(cell);
            });
            body.appendChild(dataRow);
        });
        tableElement.appendChild(body);
        scroll.appendChild(tableElement);
        shell.appendChild(scroll);
    }

    function renderCharts(pane, charts, hasResults) {
        var shell = pane.querySelector("[data-cognito-charts]");
        if (!shell) {
            return;
        }

        if (window.DashboardCharts) {
            window.DashboardCharts.destroyIn(shell);
        }
        shell.replaceChildren();
        shell.classList.toggle("metrics-empty", !hasResults);
        if (!hasResults) {
            var message = document.createElement("p");
            message.className = "text-body-secondary small mb-0";
            message.textContent = "No matching applicants found.";
            shell.appendChild(message);
            return;
        }

        charts.forEach(function (chartData) {
            var figure = document.createElement("figure");
            figure.className = "metrics-chart-card";
            figure.id = chartData.id;
            var caption = document.createElement("figcaption");
            caption.className = "metrics-chart-title";
            var title = document.createElement("span");
            title.textContent = chartData.title;
            var expand = document.createElement("button");
            expand.type = "button";
            expand.className = "metrics-chart-expand";
            expand.setAttribute("data-chart-expand", "");
            expand.setAttribute("aria-label", "Expand " + chartData.title);
            expand.textContent = "Expand";
            caption.append(title, expand);

            var chartContainer = document.createElement("div");
            chartContainer.className = "metrics-chart";
            var canvas = document.createElement("canvas");
            canvas.dataset.chartData = JSON.stringify(chartData);
            chartContainer.appendChild(canvas);
            figure.append(caption, chartContainer);
            shell.appendChild(figure);
        });

        if (window.DashboardCharts) {
            window.DashboardCharts.renderIn(shell);
            window.DashboardCharts.resizeIn(shell);
        }
    }

    function closeFilter(form) {
        var panel = form.closest(".dashboard-filter-panel");
        var pane = form.closest(".tab-pane");
        var openButton = pane && pane.querySelector("[data-filter-open]");
        var dashboard = pane && pane.querySelector("[id$='-dashboard-view']");
        if (!panel || !openButton || !dashboard) {
            return;
        }

        panel.hidden = true;
        dashboard.hidden = false;
        openButton.setAttribute("aria-expanded", "false");
        openButton.focus();
        if (window.DashboardCharts) {
            window.DashboardCharts.resizeIn(pane);
        }
    }

    function readState(form) {
        var state = {};
        new FormData(form).forEach(function (value, key) {
            if (typeof value === "string" && value.trim() !== "") {
                state[key] = value.trim();
            }
        });
        return state;
    }

    function matchingOptionValue(select, value) {
        var match = Array.prototype.slice.call(select.options).find(function (option) {
            return option.value.toLowerCase() === String(value).toLowerCase();
        });
        return match ? match.value : "";
    }

    function applyFormState(form, values) {
        values = values || {};
        var county = form.querySelector("[data-cognito-county]");
        var major = form.querySelector("[data-cognito-major]");
        if (county) county.value = matchingOptionValue(county, values.county || "");
        if (major) major.value = matchingOptionValue(major, values.major || "");
    }

    async function applyFilters(form, closeOnSuccess) {
        var pane = form.closest(".tab-pane");
        var datasetId = pane.dataset.datasetId || "cognito";
        var submitButton = form.querySelector("button[type='submit']");
        var clearButton = form.querySelector("[data-cognito-filter-clear]");
        var query = new URLSearchParams();
        var appliedState = {};
        new FormData(form).forEach(function (value, key) {
            if (typeof value === "string" && value.trim() !== "") {
                query.set(key, value.trim());
                appliedState[key] = value.trim();
            }
        });

        setError(form, "");
        if (submitButton) submitButton.disabled = true;
        if (clearButton) clearButton.disabled = true;

        try {
            var url = new URL(form.action, window.location.href);
            url.search = query.toString();
            var response = await fetch(url, {
                method: "GET",
                credentials: "same-origin",
                headers: { "Accept": "application/json" }
            });
            if (!response.ok) {
                var errorMessage = await response.text();
                throw new Error(errorMessage || "The filters could not be applied.");
            }
            if (response.redirected) {
                throw new Error("Your session may have expired. Reload the page and sign in again.");
            }

            var result = await response.json();
            updateSummary(pane, result.summary);
            renderTable(pane, result.table, result.hasResults);
            renderCharts(pane, result.charts, result.hasResults);
            if (window.DashboardFilterState) {
                window.DashboardFilterState.setApplied(datasetId, appliedState);
            }
            if (closeOnSuccess) {
                closeFilter(form);
            }
            return true;
        } catch (error) {
            setError(form, error instanceof Error ? error.message : "The filters could not be applied. Please try again.");
            return false;
        } finally {
            if (submitButton) submitButton.disabled = false;
            if (clearButton) clearButton.disabled = false;
        }
    }

    async function loadSchools(form, county, schoolSelect, schoolField) {
        var requestId = (Number(form.dataset.schoolRequestId) || 0) + 1;
        form.dataset.schoolRequestId = String(requestId);
        schoolSelect.replaceChildren();
        schoolSelect.disabled = true;

        if (!county) {
            schoolField.hidden = true;
            var initialOption = document.createElement("option");
            initialOption.value = "";
            initialOption.textContent = "Select a county first";
            schoolSelect.appendChild(initialOption);
            return;
        }

        schoolField.hidden = false;
        var loadingOption = document.createElement("option");
        loadingOption.value = "";
        loadingOption.textContent = "Loading schools...";
        schoolSelect.appendChild(loadingOption);

        try {
            var url = new URL(form.dataset.schoolsUrl, window.location.href);
            url.searchParams.set("county", county);
            var response = await fetch(url, {
                method: "GET",
                credentials: "same-origin",
                headers: { "Accept": "application/json" }
            });
            if (!response.ok) {
                var errorMessage = await response.text();
                throw new Error(errorMessage || "Schools could not be loaded.");
            }
            if (response.redirected) {
                throw new Error("Your session may have expired. Reload the page and sign in again.");
            }

            var result = await response.json();
            if (form.dataset.schoolRequestId !== String(requestId)) return;
            schoolSelect.replaceChildren();
            var placeholder = document.createElement("option");
            placeholder.value = "";
            placeholder.textContent = result.schools.length ? "All schools in county" : "No schools available";
            schoolSelect.appendChild(placeholder);
            result.schools.forEach(function (school) {
                var option = document.createElement("option");
                option.value = school;
                option.textContent = school;
                schoolSelect.appendChild(option);
            });
            schoolSelect.disabled = result.schools.length === 0;
            setError(form, "");
        } catch (error) {
            if (form.dataset.schoolRequestId === String(requestId)) {
                schoolSelect.replaceChildren();
                var errorOption = document.createElement("option");
                errorOption.value = "";
                errorOption.textContent = "Schools could not be loaded";
                schoolSelect.appendChild(errorOption);
                setError(form, error instanceof Error ? error.message : "Schools could not be loaded.");
            }
        }
    }

    document.addEventListener("DOMContentLoaded", function () {
        document.querySelectorAll("[data-cognito-filter]").forEach(function (form) {
            var pane = form.closest(".tab-pane");
            var datasetId = pane.dataset.datasetId || "cognito";
            var countySelect = form.querySelector("[data-cognito-county]");
            var schoolField = form.querySelector("[data-cognito-school-field]");
            var schoolSelect = form.querySelector("[data-cognito-school]");
            var saved = window.DashboardFilterState &&
                window.DashboardFilterState.getRestoreState(datasetId);
            if (window.DashboardFilterState) {
                window.DashboardFilterState.setApplied(datasetId, saved || {});
            }

            countySelect.addEventListener("change", function () {
                loadSchools(form, countySelect.value, schoolSelect, schoolField);
            });
            form.addEventListener("submit", function (event) {
                event.preventDefault();
                applyFilters(form, true);
            });
            form.querySelector("[data-cognito-filter-clear]").addEventListener("click", function () {
                countySelect.selectedIndex = 0;
                form.querySelector("[data-cognito-major]").selectedIndex = 0;
                loadSchools(form, "", schoolSelect, schoolField);
                applyFilters(form, false);
            });

            if (!saved) return;

            function resetRestoredState() {
                setError(form, "");
                applyFormState(form, {});
                loadSchools(form, "", schoolSelect, schoolField);
                if (window.DashboardFilterState) {
                    window.DashboardFilterState.setApplied(datasetId, {});
                }
            }

            function applyRestoredState() {
                if (Object.keys(readState(form)).length === 0) return;
                applyFilters(form, false).then(function (applied) {
                    if (!applied) resetRestoredState();
                });
            }

            applyFormState(form, saved);
            var restoredCounty = countySelect.value;
            if (restoredCounty) {
                loadSchools(form, restoredCounty, schoolSelect, schoolField).then(function () {
                    if (countySelect.value !== restoredCounty) return;
                    schoolSelect.value = matchingOptionValue(schoolSelect, saved.school || "");
                    applyRestoredState();
                });
            } else {
                applyRestoredState();
            }
        });
    });
})();
