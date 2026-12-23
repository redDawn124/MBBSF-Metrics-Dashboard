// Please see documentation at https://learn.microsoft.com/aspnet/core/client-side/bundling-and-minification
// for details on configuring this project to bundle and minify static web assets.

(function () {
    "use strict";

    var filterStorageKey = "mbbsf.dashboard.filterSnapshot.v1";

    function clearFilterSnapshot() {
        try {
            window.sessionStorage.removeItem(filterStorageKey);
        } catch (error) {
            // Ignore unavailable storage; there is nothing to clear in that case.
        }
    }

    if (window.location.pathname.toLowerCase().indexOf("login") !== -1) {
        clearFilterSnapshot();
    }

    document.addEventListener("submit", function (event) {
        var form = event.target;
        if (!form || !form.getAttribute) return;
        var action = form.getAttribute("action") || "";
        if (/\/logout$/i.test(action)) clearFilterSnapshot();
    });
})();
