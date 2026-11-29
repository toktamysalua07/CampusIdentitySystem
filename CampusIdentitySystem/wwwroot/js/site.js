// CampusIdentitySystem — интерфейс скрипттері (тақырып, мәзірлер, құпия сөз, растау терезесі, toast).
// JavaScript арқылы шығатын барлық мәтін сервер беретін #i18n JSON блогынан алынады.
(function () {
    "use strict";

    var i18n = {};
    try {
        var i18nNode = document.getElementById("i18n");
        if (i18nNode) {
            i18n = JSON.parse(i18nNode.textContent || "{}");
        }
    } catch (e) {
        i18n = {};
    }

    function t(key, arg) {
        var text = i18n[key] || key;
        return arg === undefined ? text : text.replace("{0}", arg);
    }

    var root = document.documentElement;
    var THEME_KEY = "campus-theme";
    var media = window.matchMedia ? window.matchMedia("(prefers-color-scheme: dark)") : null;

    // ---------------------------------------------------------------- Toasts
    var toastRegion = document.getElementById("toast-region");

    function dismissToast(toast) {
        if (!toast || toast.classList.contains("hiding")) {
            return;
        }
        toast.classList.add("hiding");
        window.setTimeout(function () { toast.remove(); }, 220);
    }

    function wireToast(toast) {
        var close = toast.querySelector("[data-toast-close]");
        if (close) {
            close.addEventListener("click", function () { dismissToast(toast); });
        }
        window.setTimeout(function () { dismissToast(toast); }, 6000);
    }

    function showToast(message, type) {
        if (!toastRegion) {
            return;
        }
        var template = document.getElementById("toast-template");
        if (!template) {
            return;
        }
        var toast = template.content.firstElementChild.cloneNode(true);
        if (type === "error") {
            toast.classList.add("toast-error");
            toast.setAttribute("role", "alert");
        }
        toast.querySelector(".toast-body").textContent = message;
        toastRegion.appendChild(toast);
        wireToast(toast);
    }

    if (toastRegion) {
        toastRegion.querySelectorAll(".toast").forEach(wireToast);
    }

    // ---------------------------------------------------------------- Theme
    function currentPref() {
        return root.getAttribute("data-theme-pref") || "system";
    }

    function applyTheme(pref) {
        var resolved = pref === "system" ? (media && media.matches ? "dark" : "light") : pref;
        root.setAttribute("data-theme", resolved);
        root.setAttribute("data-theme-pref", pref);
        document.querySelectorAll("[data-theme-option]").forEach(function (option) {
            option.setAttribute("aria-checked", option.getAttribute("data-theme-option") === pref ? "true" : "false");
        });
    }

    document.querySelectorAll("[data-theme-option]").forEach(function (option) {
        option.addEventListener("click", function () {
            var pref = option.getAttribute("data-theme-option");
            try {
                window.localStorage.setItem(THEME_KEY, pref);
            } catch (e) {
                // Сақтау мүмкін болмаса да тақырып ағымдағы бетте қолданылады.
            }
            applyTheme(pref);
            closeAllDropdowns();
            showToast(t("themeChanged", t("theme_" + pref)));
        });
    });

    if (media) {
        var onSystemChange = function () {
            if (currentPref() === "system") {
                applyTheme("system");
            }
        };
        if (media.addEventListener) {
            media.addEventListener("change", onSystemChange);
        } else if (media.addListener) {
            media.addListener(onSystemChange);
        }
    }
    applyTheme(currentPref());

    // ---------------------------------------------------------------- Dropdowns
    var dropdowns = Array.prototype.slice.call(document.querySelectorAll("[data-dropdown]"));

    function menuItems(menu) {
        return Array.prototype.slice.call(menu.querySelectorAll(".dropdown-item"));
    }

    function setOpen(dropdown, open, focusFirst) {
        var toggle = dropdown.querySelector(".dropdown-toggle");
        var menu = dropdown.querySelector(".dropdown-menu");
        toggle.setAttribute("aria-expanded", open ? "true" : "false");
        menu.classList.toggle("open", open);
        if (open && focusFirst) {
            var items = menuItems(menu);
            var selected = menu.querySelector("[aria-checked='true'], [aria-current='true']");
            (selected || items[0] || toggle).focus();
        }
    }

    function closeAllDropdowns(except) {
        dropdowns.forEach(function (dropdown) {
            if (dropdown !== except) {
                setOpen(dropdown, false);
            }
        });
    }

    dropdowns.forEach(function (dropdown) {
        var toggle = dropdown.querySelector(".dropdown-toggle");
        var menu = dropdown.querySelector(".dropdown-menu");

        toggle.addEventListener("click", function (event) {
            event.stopPropagation();
            var willOpen = toggle.getAttribute("aria-expanded") !== "true";
            closeAllDropdowns(dropdown);
            setOpen(dropdown, willOpen, event.detail === 0);
        });

        toggle.addEventListener("keydown", function (event) {
            if (event.key === "ArrowDown") {
                event.preventDefault();
                closeAllDropdowns(dropdown);
                setOpen(dropdown, true, true);
            }
        });

        menu.addEventListener("keydown", function (event) {
            var items = menuItems(menu);
            var index = items.indexOf(document.activeElement);
            if (event.key === "ArrowDown") {
                event.preventDefault();
                items[(index + 1) % items.length].focus();
            } else if (event.key === "ArrowUp") {
                event.preventDefault();
                items[(index - 1 + items.length) % items.length].focus();
            } else if (event.key === "Home") {
                event.preventDefault();
                items[0].focus();
            } else if (event.key === "End") {
                event.preventDefault();
                items[items.length - 1].focus();
            } else if (event.key === "Tab") {
                setOpen(dropdown, false);
            }
        });

        menu.addEventListener("click", function (event) {
            event.stopPropagation();
        });
    });

    document.addEventListener("click", function () { closeAllDropdowns(); });
    document.addEventListener("keydown", function (event) {
        if (event.key !== "Escape") {
            return;
        }
        dropdowns.forEach(function (dropdown) {
            var toggle = dropdown.querySelector(".dropdown-toggle");
            if (toggle.getAttribute("aria-expanded") === "true") {
                setOpen(dropdown, false);
                toggle.focus();
            }
        });
        closeNav();
    });

    // ---------------------------------------------------------------- Mobile navigation
    var navToggle = document.querySelector("[data-nav-toggle]");
    var nav = document.getElementById("main-nav");

    function closeNav() {
        if (navToggle && nav) {
            nav.classList.remove("open");
            navToggle.setAttribute("aria-expanded", "false");
        }
    }

    if (navToggle && nav) {
        navToggle.addEventListener("click", function () {
            var open = !nav.classList.contains("open");
            nav.classList.toggle("open", open);
            navToggle.setAttribute("aria-expanded", open ? "true" : "false");
        });
    }

    // ---------------------------------------------------------------- Password visibility
    document.querySelectorAll("[data-password-toggle]").forEach(function (button) {
        var input = document.getElementById(button.getAttribute("aria-controls"));
        if (!input) {
            return;
        }
        function sync() {
            var visible = input.type === "text";
            button.setAttribute("aria-pressed", visible ? "true" : "false");
            button.setAttribute("aria-label", visible ? t("hidePassword") : t("showPassword"));
            button.setAttribute("title", visible ? t("hidePassword") : t("showPassword"));
            button.querySelector(".when-hidden").style.display = visible ? "none" : "";
            button.querySelector(".when-visible").style.display = visible ? "" : "none";
        }
        button.addEventListener("click", function () {
            input.type = input.type === "password" ? "text" : "password";
            sync();
            input.focus();
        });
        sync();
    });

    // ---------------------------------------------------------------- Password rules checklist
    var rulesInput = document.querySelector("[data-password-rules]");
    var rulesList = document.getElementById("pw-rules");
    if (rulesInput && rulesList) {
        var checks = {
            length: function (v) { return v.length >= 8; },
            upper: function (v) { return /[A-ZА-ЯЁӘҒҚҢӨҰҮҺІ]/.test(v); },
            lower: function (v) { return /[a-zа-яёәғқңөұүһі]/.test(v); },
            digit: function (v) { return /[0-9]/.test(v); },
            special: function (v) { return /[^A-Za-z0-9]/.test(v); }
        };
        var updateRules = function () {
            var value = rulesInput.value || "";
            rulesList.querySelectorAll("[data-rule]").forEach(function (item) {
                var ok = checks[item.getAttribute("data-rule")](value);
                item.classList.toggle("ok", ok);
                item.querySelector(".rule-state").textContent = ok ? t("ruleMet") : t("ruleNotMet");
            });
        };
        rulesInput.addEventListener("input", updateRules);
        updateRules();
    }

    // ---------------------------------------------------------------- Confirmation dialog
    var dialog = document.getElementById("confirm-dialog");

    document.querySelectorAll("form[data-confirm]").forEach(function (form) {
        form.addEventListener("submit", function (event) {
            if (form.dataset.confirmed === "true") {
                return;
            }
            event.preventDefault();

            var title = form.getAttribute("data-confirm-title") || t("confirmTitle");
            var message = form.getAttribute("data-confirm-message") || t("confirmMessage");
            var okText = form.getAttribute("data-confirm-ok") || t("confirmOk");

            if (!dialog || typeof dialog.showModal !== "function") {
                if (window.confirm(title + "\n\n" + message)) {
                    form.dataset.confirmed = "true";
                    form.submit();
                }
                return;
            }

            dialog.querySelector("[data-dialog-title]").textContent = title;
            dialog.querySelector("[data-dialog-message]").textContent = message;
            var okButton = dialog.querySelector("[data-dialog-ok]");
            okButton.querySelector("span").textContent = okText;

            var onClose = function () {
                dialog.removeEventListener("close", onClose);
                if (dialog.returnValue === "confirm") {
                    form.dataset.confirmed = "true";
                    var submitter = form.querySelector("button[type='submit']");
                    if (submitter) {
                        submitter.disabled = true;
                    }
                    form.submit();
                }
            };
            dialog.returnValue = "";
            dialog.addEventListener("close", onClose);
            dialog.showModal();
            dialog.querySelector("[data-dialog-cancel]").focus();
        });
    });

    if (dialog) {
        dialog.addEventListener("click", function (event) {
            // Фонды басу терезені жабады (бас тарту).
            if (event.target === dialog) {
                dialog.close("cancel");
            }
        });
    }
})();
