// Theme switcher for UniLab.
// Preference values mirror Shared.Theme: "SYSTEM" | "LIGHT" | "DARK".
// The resolved theme ("light" | "dark") is written to <html data-theme> (our tokens)
// and <html data-bs-theme> (Bootstrap components).
(function () {
    const STORAGE_KEY = "unilab.theme";
    const media = window.matchMedia ? window.matchMedia("(prefers-color-scheme: dark)") : null;
    let current = "SYSTEM";

    function normalize(pref) {
        const value = String(pref || "").toUpperCase();
        return value === "LIGHT" || value === "DARK" ? value : "SYSTEM";
    }

    function resolve(pref) {
        if (pref === "DARK") return "dark";
        if (pref === "LIGHT") return "light";
        return media && media.matches ? "dark" : "light";
    }

    function apply(pref) {
        current = normalize(pref);
        const theme = resolve(current);
        const root = document.documentElement;
        root.setAttribute("data-theme", theme);
        root.setAttribute("data-bs-theme", theme);
        return theme;
    }

    function stored() {
        try { return normalize(localStorage.getItem(STORAGE_KEY)); } catch { return "SYSTEM"; }
    }

    window.unilabTheme = {
        // Apply and remember the preference (after it was saved).
        set(pref) {
            const value = normalize(pref);
            try { localStorage.setItem(STORAGE_KEY, value); } catch { /* storage disabled */ }
            return apply(value);
        },
        // Apply without remembering (live preview in Settings).
        preview(pref) { return apply(pref); },
        // Re-apply the remembered preference (e.g. leaving Settings without saving).
        restore() { return apply(stored()); },
        get() { return stored(); }
    };

    // Follow the OS while the preference is "System".
    if (media) {
        const onChange = () => { if (current === "SYSTEM") apply("SYSTEM"); };
        media.addEventListener ? media.addEventListener("change", onChange) : media.addListener(onChange);
    }

    apply(stored());
})();
