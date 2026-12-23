(function () {
    "use strict";

    function setError(form, message) {
        var error = form.querySelector("[data-coursera-error]");
        error.textContent = message;
        error.hidden = !message;
    }

    function updateSummary(pane, summary) {
        var panel = pane.querySelector("[data-dashboard-summary]");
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
        var shell = pane.querySelector("[data-coursera-table]");
        shell.replaceChildren();
        shell.classList.toggle("metrics-empty", !hasResults);
        if (!hasResults) {
            var message = document.createElement("p");
            message.className = "text-body-secondary small mb-0";
            message.textContent = "No matching students found for this course.";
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
        var shell = pane.querySelector("[data-coursera-charts]");
        if (window.DashboardCharts) window.DashboardCharts.destroyIn(shell);
        shell.replaceChildren();
        shell.classList.toggle("metrics-empty", !hasResults);
        if (!hasResults) {
            var message = document.createElement("p");
            message.className = "text-body-secondary small mb-0";
            message.textContent = "No chart data available for this course.";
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
        var openButton = pane.querySelector("[data-filter-open]");
        var dashboard = pane.querySelector("[id$='-dashboard-view']");
        panel.hidden = true;
        dashboard.hidden = false;
        openButton.setAttribute("aria-expanded", "false");
        openButton.focus();
        if (window.DashboardCharts) window.DashboardCharts.resizeIn(pane);
    }

    function readState(form) {
        var sort = form.querySelector("[name='courseraSort']:checked");
        return {
            course: form.querySelector("[name='course']").value,
            courseraSort: sort ? sort.value : ""
        };
    }

    function applyFormState(form, values) {
        if (!values) return;
        var courseSelect = form.querySelector("[name='course']");
        if (values.course) {
            var matchingCourse = Array.prototype.slice.call(courseSelect.options).find(function (option) {
                return option.value.toLowerCase() === String(values.course).toLowerCase();
            });
            if (matchingCourse) courseSelect.value = matchingCourse.value;
        }
        if (values.courseraSort) {
            var sorts = form.querySelectorAll("[name='courseraSort']");
            Array.prototype.forEach.call(sorts, function (input) {
                input.checked = input.value === values.courseraSort;
            });
        }
    }

    async function applyFilters(form, closeOnSuccess) {
        if (!form.reportValidity()) return false;

        var requestId = (Number(form.dataset.filterRequestId) || 0) + 1;
        form.dataset.filterRequestId = String(requestId);
        var pane = form.closest(".tab-pane");
        var datasetId = pane.dataset.datasetId || "coursera";
        var submitButton = form.querySelector("button[type='submit']");
        var course = form.querySelector("[name='course']").value;
        var sort = form.querySelector("[name='courseraSort']:checked").value;
        setError(form, "");
        submitButton.disabled = true;

        try {
            var url = new URL(form.action, window.location.href);
            url.searchParams.set("course", course);
            url.searchParams.set("courseraSort", sort);
            var response = await fetch(url, {
                method: "GET",
                credentials: "same-origin",
                headers: { "Accept": "application/json" }
            });
            if (!response.ok) {
                var errorMessage = await response.text();
                throw new Error(errorMessage || "The Coursera filters could not be applied.");
            }
            if (response.redirected) {
                throw new Error("Your session may have expired. Reload the page and sign in again.");
            }

            var result = await response.json();
            if (form.dataset.filterRequestId !== String(requestId)) return false;
            pane.querySelector("[data-coursera-selected-course]").textContent = result.selectedCourse;
            var values = {
                studentsEnrolled: result.kpis.studentsEnrolled,
                averageCompletion: Number(result.kpis.averageCompletion).toFixed(1) + "%",
                averageHoursSpent: Number(result.kpis.averageHoursSpent).toFixed(1)
            };
            Object.keys(values).forEach(function (name) {
                pane.querySelector('[data-coursera-kpi="' + name + '"]').textContent = values[name];
            });
            updateSummary(pane, result.summary);
            renderTable(pane, result.table, result.hasResults);
            renderCharts(pane, result.charts, result.hasResults);
            if (window.DashboardFilterState) {
                window.DashboardFilterState.setApplied(datasetId, { course: course, courseraSort: sort });
            }
            if (closeOnSuccess) closeFilter(form);
            return true;
        } catch (error) {
            if (form.dataset.filterRequestId === String(requestId)) {
                setError(form, error instanceof Error ? error.message : "The Coursera filters could not be applied. Please try again.");
                return false;
            }
            return false;
        } finally {
            if (form.dataset.filterRequestId === String(requestId)) {
                submitButton.disabled = false;
            }
        }
    }

    document.addEventListener("DOMContentLoaded", function () {
        document.querySelectorAll("[data-coursera-filter]").forEach(function (form) {
            var pane = form.closest(".tab-pane");
            var datasetId = pane.dataset.datasetId || "coursera";
            var initialState = readState(form);
            var saved = window.DashboardFilterState &&
                window.DashboardFilterState.getRestoreState(datasetId);
            var hasSavedState = Boolean(saved && (saved.course || saved.courseraSort));
            if (window.DashboardFilterState) {
                window.DashboardFilterState.setApplied(datasetId, hasSavedState ? saved : initialState);
            }

            form.addEventListener("submit", function (event) {
                event.preventDefault();
                applyFilters(form, true);
            });
            form.querySelector("[name='course']").addEventListener("change", function () {
                applyFilters(form, false);
            });

            if (!hasSavedState) return;

            applyFormState(form, saved);
            var courseSelect = form.querySelector("[name='course']");
            if (!courseSelect.value || courseSelect.disabled) {
                applyFormState(form, initialState);
                if (window.DashboardFilterState) {
                    window.DashboardFilterState.setApplied(datasetId, initialState);
                }
                return;
            }

            applyFilters(form, false).then(function (applied) {
                if (applied) return;
                setError(form, "");
                applyFormState(form, initialState);
                if (window.DashboardFilterState) {
                    window.DashboardFilterState.setApplied(datasetId, initialState);
                }
            });
        });
    });
})();
