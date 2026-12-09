import { useState, type FormEvent } from 'react'
import { Navigate, useNavigate } from 'react-router-dom'
import styles from '../styles/LoginPage.module.css'
import { api } from '../api/client'
import { ContentType } from '../api/api'
import { getUserRole, homePath, isAuthenticated } from '../utils/auth'

// Same rule as the server and as creating an account
const MinLength = 12

export default function ChangePasswordPage() {
    const navigate = useNavigate()
    const [currentPassword, setCurrentPassword] = useState('')
    const [newPassword, setNewPassword] = useState('')
    const [repeatPassword, setRepeatPassword] = useState('')
    const [showPasswords, setShowPasswords] = useState(false)
    const [error, setError] = useState<string | null>(null)
    const [isSending, setIsSending] = useState(false)

    // Only for logged-in users
    if (!isAuthenticated()) return <Navigate to="/login" replace />

    async function handleSubmit(event: FormEvent) {
        event.preventDefault()
        setError(null)

        // Quick checks before asking the server; the server checks again and has the final say
        if (!currentPassword || !newPassword || !repeatPassword) {
            setError('Please fill in all three fields.')
            return
        }
        if (newPassword.length < MinLength) {
            setError(`The new password must have at least ${MinLength} characters.`)
            return
        }
        if (newPassword !== repeatPassword) {
            setError('The two new passwords are not the same.')
            return
        }
        if (newPassword === currentPassword) {
            setError('The new password must be different from the current one.')
            return
        }

        setIsSending(true)
        try {
            const response = await api.request<{ token: string }>({
                path: '/api/auth/change-password',
                method: 'POST',
                body: { currentPassword, newPassword },
                type: ContentType.Json,
                format: 'json',
            })

            // The new token no longer says "must change password"
            sessionStorage.setItem('token', response.data.token)
            navigate(homePath(getUserRole()), { replace: true })
        } catch (err) {
            // The server sends { detail: "..." } for its own rules
            const detail = (err as { error?: { detail?: string } })?.error?.detail
            setError(detail ?? 'Could not change the password. Try again.')
        } finally {
            setIsSending(false)
        }
    }

    function signOut() {
        sessionStorage.removeItem('token')
        navigate('/login', { replace: true })
    }

    return (
        <div className={styles.page}>
            <form className={styles.card} onSubmit={handleSubmit} noValidate>
                <span className={styles.brand}>Business Esbjerg</span>
                <h1>Choose your password</h1>
                <p className={styles.hint}>
                    Your account was made with a temporary password. Choose your own before you continue.
                </p>

                {error && <div role="alert" className={styles.error}>{error}</div>}

                <label className={styles.field}>
                    Temporary password
                    <input
                        className={styles.input}
                        type={showPasswords ? 'text' : 'password'}
                        autoComplete="current-password"
                        value={currentPassword}
                        onChange={(e) => setCurrentPassword(e.target.value)}
                    />
                </label>

                <label className={styles.field}>
                    New password
                    <input
                        className={styles.input}
                        type={showPasswords ? 'text' : 'password'}
                        autoComplete="new-password"
                        placeholder={`At least ${MinLength} characters`}
                        value={newPassword}
                        onChange={(e) => setNewPassword(e.target.value)}
                    />
                </label>

                <label className={styles.field}>
                    Repeat new password
                    <input
                        className={styles.input}
                        type={showPasswords ? 'text' : 'password'}
                        autoComplete="new-password"
                        value={repeatPassword}
                        onChange={(e) => setRepeatPassword(e.target.value)}
                    />
                </label>

                <button
                    type="button"
                    className={styles.toggle}
                    onClick={() => setShowPasswords(!showPasswords)}
                    aria-pressed={showPasswords}
                >
                    {showPasswords ? 'Hide passwords' : 'Show passwords'}
                </button>

                <button type="submit" className={styles.submit} disabled={isSending}>
                    {isSending ? 'Saving…' : 'Save password'}
                </button>

                <button type="button" className={styles.toggle} onClick={signOut}>
                    Sign out
                </button>
            </form>
        </div>
    )
}