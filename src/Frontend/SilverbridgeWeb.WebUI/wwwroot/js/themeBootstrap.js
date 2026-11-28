(() => {
    let preference = "System";
    try {
        preference = window.localStorage.getItem("silverbridge-theme-preference") ?? "System";
    } catch (error) {
        console.warn("Unable to read the theme preference", error);
    }
    const systemIsDark = window.matchMedia("(prefers-color-scheme: dark)").matches;
    const isDarkMode = preference === "Dark" || preference === "System" && systemIsDark;

    document.documentElement.dataset.themePreference = preference.toLowerCase();
    document.documentElement.style.colorScheme = isDarkMode ? "dark" : "light";
})();
