
export function isAuthenticated(): boolean {
    const token = sessionStorage.getItem('token')

    if (!token) return false

    try {
        const payload = JSON.parse(
            atob(token.split('.')[1].replace(/-/g, '+').replace(/_/g, '/'))
        )

        if (typeof payload.exp !== 'number' ||
            payload.exp * 1000 <= Date.now()) {
            sessionStorage.removeItem('token')
            return false
        }

        return true
    } catch {
        sessionStorage.removeItem('token')
        return false
    }
}
export function getUserRole(): string | null {
    const token = sessionStorage.getItem('token')

    if (!token || !isAuthenticated()) return null

    try {
        const payload = JSON.parse(
            atob(token.split('.')[1].replace(/-/g, '+').replace(/_/g, '/'))
        )

        return typeof payload.role === 'string' ? payload.role : null
    } catch {
        return null
    }
}
