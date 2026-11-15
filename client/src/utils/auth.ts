// Reads the claims from the middle part of the token; null if missing or broken
function readPayload(): Record<string, unknown> | null {
    const token = sessionStorage.getItem('token')
    if (!token) return null

    try {
        const base64 = token.split('.')[1].replace(/-/g, '+').replace(/_/g, '/')
        // atob gives raw bytes; TextDecoder turns them into text so æ, ø and å survive
        const bytes = Uint8Array.from(atob(base64), (c) => c.charCodeAt(0))
        return JSON.parse(new TextDecoder().decode(bytes))
    } catch {
        return null
    }
}

export function isAuthenticated(): boolean {
    const payload = readPayload()

    // Missing, broken or expired token: remove it and treat the user as logged out
    if (!payload || typeof payload.exp !== 'number' || payload.exp * 1000 <= Date.now()) {
        sessionStorage.removeItem('token')
        return false
    }

    return true
}

export function getUserRole(): string | null {
    if (!isAuthenticated()) return null
    const role = readPayload()?.role
    return typeof role === 'string' ? role : null
}

// Shows who is logged in; falls back to email if the token has no name
export function getUserName(): string | null {
    if (!isAuthenticated()) return null
    const payload = readPayload()
    const name = payload?.name ?? payload?.unique_name ?? payload?.email
    return typeof name === 'string' ? name : null
}