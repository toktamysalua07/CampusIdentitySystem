// Тақырыпты бет көрсетілмей тұрып қолданады (жыпылықтаудың алдын алу).
// Бұл файл <head> ішінде синхронды түрде жүктеледі.
(function () {
    var pref = "system";
    try {
        pref = window.localStorage.getItem("campus-theme") || "system";
    } catch (e) {
        // localStorage қолжетімсіз болса — жүйелік режим.
    }
    if (pref !== "light" && pref !== "dark") {
        pref = "system";
    }
    var prefersDark = window.matchMedia && window.matchMedia("(prefers-color-scheme: dark)").matches;
    var resolved = pref === "system" ? (prefersDark ? "dark" : "light") : pref;
    var root = document.documentElement;
    root.setAttribute("data-theme", resolved);
    root.setAttribute("data-theme-pref", pref);
})();
