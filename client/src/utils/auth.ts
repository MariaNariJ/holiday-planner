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

    if (!payload || typeof payload.exp !== 'number' || payload.exp * 1000 <= Date.now()) {
        sessionStorage.removeItem('token')
        return false
    }

    return true
}

function readClaim(key: string): string | null {
    if (!isAuthenticated()) return null
    const value = readPayload()?.[key]
    return typeof value === 'string' ? value : null
}

export function getUserRole(): string | null {
    return readClaim('role')
}

export function getUserId(): string | null {
    return readClaim('sub')
}

export function mustChangePassword(): boolean {
    return readClaim('must_change_password') === 'true'
}

export function getUserName(): string | null {
    return readClaim('name') ?? readClaim('unique_name') ?? readClaim('email')
}

export function homePath(role: string | null): string {
    if (mustChangePassword()) return '/change-password'
    if (role === 'employee') return '/my-holiday'
    if (role === 'accounting') return '/approvals'
    if (role === 'system_owner') return '/employees'
    return '/login'
}