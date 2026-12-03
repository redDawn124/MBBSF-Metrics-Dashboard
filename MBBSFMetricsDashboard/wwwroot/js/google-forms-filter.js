(function () {
    "use strict";

    function setError(form, message) {
        var error = form.querySelector("[data-google-forms-error]");
        if (!error) {
            return;
        }

        error.textContent = message;
        error.hidden = !message;
    }

    function updateKpis(pane, kpis) {
        var values = {
            totalInteractions: kpis.totalInteractions,
            uniqueMentors: kpis.uniqueMentors,
            uniqueMentees: kpis.uniqueMentees
        };

        Object.keys(values).forEach(function (name) {
            var value = pane.querySelector('[data-google-forms-kpi="' + name + '"]');
            if (value) {
                value.textContent = values[name];
            }
        });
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
        var shell = pane.querySelector("[data-google-forms-table]");
        if (!shell) {
            return;
        }

        shell.replaceChildren();
        shell.classList.toggle("metrics-empty", !hasResults);

        if (!hasResults) {
            var message = document.createElement("p");
            message.className = "text-body-secondary small mb-0";
            message.textContent = "No matching results found";
            shell.appendChild(message);
            return;
        }

        var scroll = document.createElement("div");
        scroll.className = "metrics-table-scroll";
        var element = document.createElement("table");
        element.className = "table table-sm table-striped align-middle mb-0 metrics-table-fixed";
        var head = document.createElement("thead");
        var headerRow = document.createElement("tr");
        table.columns.forEach(function (column) {
            var header = document.createElement("th");
            header.scope = "col";
            header.textContent = column;
            headerRow.appendChild(header);
        });
        head.appendChild(headerRow);
        element.appendChild(head);

        var body = document.createElement("tbody");
        table.rows.forEach(function (row, rowIndex) {
            var dataRow = document.createElement("tr");
            row.forEach(function (cellValue, columnIndex) {
                var cell = document.createElement("td");
                if (table.truncateColumnIndex === columnIndex) {
                    cell.className = "metrics-table-truncate";
                    cell.title = cellValue;
                    var text = document.createElement("span");
                    text.textContent = cellValue;
                    var noteId = "google-forms-filter-note-" + rowIndex;
                    var toggle = document.createElement("button");
                    toggle.type = "button";
                    toggle.className = "metrics-note-toggle";
                    toggle.setAttribute("data-note-toggle", "");
                    toggle.setAttribute("aria-controls", noteId);
                    toggle.setAttribute("aria-expanded", "false");
                    toggle.textContent = "Show note";
                    cell.append(text, toggle);
                } else {
                    cell.textContent = cellValue;
                }
                dataRow.appendChild(cell);
            });
            body.appendChild(dataRow);

            if (table.truncateColumnIndex != null) {
                var detailsRow = document.createElement("tr");
                detailsRow.className = "metrics-note-row";
                detailsRow.id = "google-forms-filter-note-" + rowIndex;
                detailsRow.hidden = true;
                var detailsCell = document.createElement("td");
                detailsCell.colSpan = table.columns.length;
                var detailsText = document.createElement("p");
                detailsText.className = "metrics-note-text mb-0";
                detailsText.textContent = row[table.truncateColumnIndex] || "";
                detailsCell.appendChild(detailsText);
                detailsRow.appendChild(detailsCell);
                body.appendChild(detailsRow);
            }
        });

        element.appendChild(body);
        scroll.appendChild(element);
        shell.appendChild(scroll);
    }

    function renderCharts(pane, charts, hasResults) {
        var shell = pane.querySelector("[data-google-forms-charts]");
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
            message.textContent = "No matching results found";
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

    async function applyFilters(form, closeOnSuccess) {
        if (!form.reportValidity()) {
            return;
        }

        var pane = form.closest(".tab-pane");
        var submitButton = form.querySelector("button[type='submit']");
        var clearButton = form.querySelector("[data-filter-clear]");
        var query = new URLSearchParams();
        new FormData(form).forEach(function (value, key) {
            if (typeof value === "string" && value.trim() !== "") {
                query.set(key, value.trim());
            }
        });

        setError(form, "");
        if (submitButton) {
            submitButton.disabled = true;
        }
        if (clearButton) {
            clearButton.disabled = true;
        }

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
            updateKpis(pane, result.kpis);
            updateSummary(pane, result.summary);
            renderTable(pane, result.table, result.hasResults);
            renderCharts(pane, result.charts, result.hasResults);
            if (closeOnSuccess) {
                closeFilter(form);
            }
        } catch (error) {
            setError(form, error instanceof Error ? error.message : "The filters could not be applied. Please try again.");
        } finally {
            if (submitButton) {
                submitButton.disabled = false;
            }
            if (clearButton) {
                clearButton.disabled = false;
            }
        }
    }

    document.addEventListener("DOMContentLoaded", function () {
        document.querySelectorAll("[data-google-forms-filter]").forEach(function (form) {
            form.addEventListener("submit", function (event) {
                event.preventDefault();
                applyFilters(form, true);
            });

            var clearButton = form.querySelector("[data-filter-clear]");
            if (clearButton) {
                clearButton.addEventListener("click", function () {
                    form.querySelectorAll("select").forEach(function (select) {
                        select.selectedIndex = 0;
                    });
                    form.querySelectorAll("input[type='number']").forEach(function (input) {
                        input.value = "";
                    });
                    applyFilters(form, false);
                });
            }
        });
    });
})();
