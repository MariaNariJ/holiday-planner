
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
