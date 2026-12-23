(function () {
    "use strict";

    var storageKey = "mbbsf.dashboard.filterSnapshot.v1";
    var restoreStates = {};
    var appliedStates = {};

    function copy(values) {
        var result = {};
        if (!values || typeof values !== "object") return result;
        Object.keys(values).forEach(function (key) {
            result[key] = values[key];
        });
        return result;
    }

    function persistSnapshot() {
        var datasets = {};
        Object.keys(appliedStates).forEach(function (datasetId) {
            datasets[datasetId] = copy(appliedStates[datasetId]);
        });

        try {
            window.sessionStorage.setItem(storageKey, JSON.stringify({ datasets: datasets }));
        } catch (error) {
            // Storage can be unavailable in privacy modes or when the quota is full.
            // Filtering still works for the current page in that case.
        }
    }

    function consumeRestoreSnapshot() {
        var url = new URL(window.location.href);
        if (url.searchParams.get("restoreFilters") !== "1") return;

        try {
            var raw = window.sessionStorage.getItem(storageKey);
            window.sessionStorage.removeItem(storageKey);
            if (raw) {
                var snapshot = JSON.parse(raw);
                if (snapshot && snapshot.datasets && typeof snapshot.datasets === "object") {
                    restoreStates = snapshot.datasets;
                }
            }
        } catch (error) {
            restoreStates = {};
        }

        // The marker is single-use, so refreshing the restored dashboard does not
        // reapply an old selection.
        url.searchParams.delete("restoreFilters");
        window.history.replaceState(null, "", url.pathname + url.search + url.hash);
    }

    consumeRestoreSnapshot();

    window.DashboardFilterState = {
        getRestoreState: function (datasetId) {
            var state = restoreStates[datasetId];
            return state && typeof state === "object" ? copy(state) : null;
        },
        setApplied: function (datasetId, values) {
            appliedStates[datasetId] = copy(values);
            persistSnapshot();
        },
        getApplied: function (datasetId) {
            return copy(appliedStates[datasetId]);
        }
    };

    document.addEventListener("DOMContentLoaded", function () {
        document.querySelectorAll("[data-edit-data-link]").forEach(function (link) {
            link.addEventListener("click", persistSnapshot);
        });
    });
})();
