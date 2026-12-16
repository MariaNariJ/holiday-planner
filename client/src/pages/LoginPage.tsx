import { useState, type FormEvent } from 'react'
import { useNavigate } from 'react-router-dom'
import styles from '../styles/LoginPage.module.css'
import { api } from '../api/client'
import { ContentType } from '../api/api'
import { homePath } from '../utils/auth'

export default function LoginPage() {
    const navigate = useNavigate()
    const [email, setEmail] = useState('')
    const [password, setPassword] = useState('')
    const [showPassword, setShowPassword] = useState(false)
    const [error, setError] = useState<string | null>(null)


    async function handleSubmit(event: FormEvent) {
        event.preventDefault()
        setError(null)

        if (!email.trim() || !password) {
            setError('Please enter your email and password.')
            return
        }

        try {
            const response = await api.request<{
                token: string
                user: {
                    id: string
                    email: string
                    fullName: string
                    role: string
                }
            }>({
                path: '/api/auth/login',
                method: 'POST',
                body: { email: email.trim(), password },
                type: ContentType.Json,
                format: 'json'
            })

            sessionStorage.setItem('token', response.data.token)

            navigate(homePath(response.data.user.role))
        } catch {
            setError('Invalid email or password.')
        }
    }


    return (
        <div className={styles.page}>
            <form className={styles.card} onSubmit={handleSubmit} noValidate>
                <span className={styles.brand}>Business Esbjerg</span>
                <h1>Sign in</h1>

                {error && <div role="alert" className={styles.error}>{error}</div>}

                <label className={styles.field}>
                    Work email
                    <input
                        className={styles.input}
                        type="email"
                        autoComplete="username"
                        placeholder="name@businessesbjerg.com"
                        value={email}
                        onChange={(e) => setEmail(e.target.value)}
                    />
                </label>

                <label className={styles.field}>
                    Password
                    <input
                        className={styles.input}
                        type={showPassword ? 'text' : 'password'}
                        autoComplete="current-password"
                        placeholder="Enter your password"
                        value={password}
                        onChange={(e) => setPassword(e.target.value)}
                    />
                </label>

                <button
                    type="button"
                    className={styles.toggle}
                    onClick={() => setShowPassword(!showPassword)}
                    aria-pressed={showPassword}
                >
                    {showPassword ? 'Hide password' : 'Show password'}
                </button>

                <button type="submit" className={styles.submit}>Sign in</button>

                <p className={styles.hint}>Accounts are created by accounting. Contact them if you can't sign in.</p>
            </form>
        </div>
    )
}