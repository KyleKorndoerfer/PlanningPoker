// The avatar picker's only script. Blazor can render a <dialog> but cannot open it as a modal
// (which traps focus, dims the page and closes on Esc), and it cannot set a cookie from inside
// the live connection, so these two browser calls are made here.

export function showModal(dialog) {
    if (dialog && !dialog.open) {
        dialog.showModal();
    }
}

// Remembers the last avatar picked ("packId/avatarId") for 30 days; null forgets it.
export function remember(name, value, maxAgeSeconds) {
    const secure = location.protocol === "https:" ? "; Secure" : "";
    document.cookie = value
        ? `${name}=${encodeURIComponent(value)}; Max-Age=${maxAgeSeconds}; Path=/; SameSite=Lax${secure}`
        : `${name}=; Max-Age=0; Path=/; SameSite=Lax${secure}`;
}
