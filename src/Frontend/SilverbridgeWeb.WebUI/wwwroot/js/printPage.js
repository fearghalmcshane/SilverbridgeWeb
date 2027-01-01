// Returns before the print window opens, because that window stops the page's scripts until it is closed.
export function printPage() {
    setTimeout(() => window.print());
}
