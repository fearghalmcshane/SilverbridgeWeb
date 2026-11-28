const storageKey = "silverbridge-theme-preference";
const validPreferences = new Set(["System", "Light", "Dark"]);

let mediaQuery;
let mediaQueryHandler;
let currentPreference;

export function initialize(dotNetReference) {
    dispose();

    currentPreference ??= getStoredPreference();
    mediaQuery = window.matchMedia("(prefers-color-scheme: dark)");
    mediaQueryHandler = event => {
        applyEffectiveTheme(currentPreference, event.matches);
        dotNetReference.invokeMethodAsync("OnSystemThemeChanged", event.matches);
    };
    mediaQuery.addEventListener("change", mediaQueryHandler);

    applyEffectiveTheme(currentPreference, mediaQuery.matches);

    return { preference: currentPreference, systemIsDark: mediaQuery.matches };
}

export function setPreference(preference) {
    const normalizedPreference = validPreferences.has(preference) ? preference : "System";

    currentPreference = normalizedPreference;
    try {
        if (normalizedPreference === "System") {
            window.localStorage.removeItem(storageKey);
        } else {
            window.localStorage.setItem(storageKey, normalizedPreference);
        }
    } catch (error) {
        console.warn("Unable to persist the theme preference", error);
    }

    const systemIsDark = mediaQuery?.matches ?? window.matchMedia("(prefers-color-scheme: dark)").matches;
    applyEffectiveTheme(normalizedPreference, systemIsDark);
    return getEffectiveDarkMode(normalizedPreference, systemIsDark);
}

export function dispose() {
    if (mediaQuery && mediaQueryHandler) {
        mediaQuery.removeEventListener("change", mediaQueryHandler);
    }

    mediaQuery = undefined;
    mediaQueryHandler = undefined;
}

function getStoredPreference() {
    try {
        const preference = window.localStorage.getItem(storageKey);
        return validPreferences.has(preference) ? preference : "System";
    } catch (error) {
        console.warn("Unable to read the theme preference", error);
        return "System";
    }
}

function getEffectiveDarkMode(preference, systemIsDark) {
    return preference === "Dark" || preference === "System" && systemIsDark;
}

function applyEffectiveTheme(preference, systemIsDark) {
    const isDarkMode = getEffectiveDarkMode(preference, systemIsDark);
    document.documentElement.dataset.themePreference = preference.toLowerCase();
    document.documentElement.style.colorScheme = isDarkMode ? "dark" : "light";
}
