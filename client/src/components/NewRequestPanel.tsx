import { useEffect, useState, type FormEvent } from 'react'
import type { Account, HolidayRequest } from '../types'
import { calculateHolidayHours, checkRequest } from '../utils/holiday'
import { api, toHolidayRequest } from '../api/client'
import styles from '../styles/NewRequestPanel.module.css'

type Props = {
    available: Record<Account, number>
    onClose: () => void
    onSubmit: (request: HolidayRequest) => void
}

type DisplayCheck = { state: 'ok' | 'bad' | 'todo'; text: string }

// Turns an error from the API into readable messages.
// Our rules send { errors: [...] }, ASP.NET validation sends { errors: { Field: [...] } }.
function readServerErrors(error: unknown): string[] {
    const body = (error as { error?: unknown })?.error
    if (typeof body === 'string') return [body]

    const errors = (body as { errors?: unknown })?.errors
    if (Array.isArray(errors)) return errors as string[]
    if (errors && typeof errors === 'object') return Object.values(errors).flat() as string[]

    return ['Could not send the request. Try again later.']
}

export default function NewRequestPanel({ available, onClose, onSubmit }: Props) {
    const [account, setAccount] = useState<Account>('weeks_1_5')
    const [fromDate, setFromDate] = useState('')
    const [toDate, setToDate] = useState('')
    const [comment, setComment] = useState('')
    const [isSending, setIsSending] = useState(false)
    const [serverErrors, setServerErrors] = useState<string[]>([])

    const hasDates = fromDate !== '' && toDate !== ''
    const { days, hours } = calculateHolidayHours(fromDate, toDate)
    const balanceAfter = available[account] - hours
    const checks = hasDates ? checkRequest(account, fromDate, toDate, days, hours, available[account]) : []
    const isValid = hasDates && checks.every((c) => c.ok)

    // Before dates are picked, show the rules in grey so the user knows what is needed
    const displayChecks: DisplayCheck[] = hasDates
        ? checks.map((c) => ({ state: c.ok ? 'ok' : 'bad', text: c.text }))
        : [
            { state: 'todo', text: 'Weekends and public holidays are not counted' },
            {
                state: 'todo',
                text: account === 'weeks_1_5'
                    ? 'At least 1 month notice (3 months for main holiday)'
                    : 'The 6th week is placed at your request',
            },
            { state: 'todo', text: 'Your balance must cover the request' },
        ]

    const icon = { ok: '✓', bad: '✕', todo: '–' }
    const iconClass = { ok: styles.iconOk, bad: styles.iconBad, todo: styles.iconTodo }

    // Close the panel when the user presses Escape
    useEffect(() => {
        function handleKey(event: KeyboardEvent) {
            if (event.key === 'Escape') onClose()
        }
        window.addEventListener('keydown', handleKey)
        return () => window.removeEventListener('keydown', handleKey)
    }, [onClose])

    async function handleSubmit(event: FormEvent) {
        event.preventDefault()
        if (!isValid || isSending) return

        setIsSending(true)
        setServerErrors([])

        try {
            const res = await api.api.holidayRequestsCreate({
                account,
                fromDate,
                toDate,
                comment: comment.trim() || undefined,
            })
            // The server decides id, hours and status, so we use its answer.
            onSubmit(toHolidayRequest(res.data))
        } catch (error) {
            // The server has the final say on the rules, so show its reasons.
            setServerErrors(readServerErrors(error))
        } finally {
            setIsSending(false)
        }
    }

    return (
        <div className={styles.overlay} onClick={onClose}>
            <form
                className={styles.panel}
                role="dialog"
                aria-modal="true"
                aria-labelledby="new-request-title"
                onClick={(e) => e.stopPropagation()}
                onSubmit={handleSubmit}
            >
                <div className={styles.top}>
                    <h2 id="new-request-title">New holiday request</h2>
                    <button type="button" className={styles.close} onClick={onClose} aria-label="Close">
                        ×
                    </button>
                </div>

                <div className={styles.body}>
                    <label className={styles.field}>
                        Holiday type
                        <select
                            className={styles.input}
                            value={account}
                            onChange={(e) => setAccount(e.target.value as Account)}
                            autoFocus
                        >
                            <option value="weeks_1_5">Holiday · weeks 1–5 ({available.weeks_1_5.toFixed(1)} h left)</option>
                            <option value="week_6">6th holiday week ({available.week_6.toFixed(1)} h left)</option>
                        </select>
                    </label>

                    <div className={styles.dates}>
                        <label className={styles.field}>
                            First day
                            <input
                                className={styles.input}
                                type="date"
                                value={fromDate}
                                onChange={(e) => setFromDate(e.target.value)}
                            />
                        </label>
                        <label className={styles.field}>
                            Last day
                            <input
                                className={styles.input}
                                type="date"
                                value={toDate}
                                min={fromDate || undefined}
                                onChange={(e) => setToDate(e.target.value)}
                            />
                        </label>
                    </div>
                    <p className={styles.hint}>Whole days only. Weekends and public holidays are skipped.</p>

                    <div className={styles.summary} aria-live="polite">
                        <div className={styles.stat}>
                            <span className={styles.statLabel}>Working days</span>
                            <span className={styles.statValue}>{hasDates ? days : '–'}</span>
                        </div>
                        <div className={styles.stat}>
                            <span className={styles.statLabel}>Costs</span>
                            <span className={styles.statValue}>{hasDates ? `${hours.toFixed(1)} h` : '–'}</span>
                        </div>
                        <div className={styles.stat}>
                            <span className={styles.statLabel}>Left after</span>
                            <span className={`${styles.statValue} ${hasDates && balanceAfter < 0 ? styles.negative : ''}`}>
                                {hasDates ? `${balanceAfter.toFixed(1)} h` : '–'}
                            </span>
                        </div>
                    </div>

                    <ul className={styles.checks} aria-label="Rule check">
                        {displayChecks.map((c) => (
                            <li key={c.text} className={styles.check}>
                                <span className={iconClass[c.state]} aria-hidden="true">{icon[c.state]}</span>
                                <span className={c.state === 'todo' ? styles.todoText : undefined}>{c.text}</span>
                            </li>
                        ))}
                    </ul>

                    <label className={`${styles.field} ${styles.commentField}`}>
                        Comment (optional)
                        <textarea
                            className={styles.input}
                            value={comment}
                            onChange={(e) => setComment(e.target.value)}
                        />
                    </label>
                </div>

                <div className={styles.bottomStack}>
                    {serverErrors.length > 0 && (
                        <div role="alert">
                            {serverErrors.map((message) => (
                                <p key={message} className={styles.blocked}>{message}</p>
                            ))}
                        </div>
                    )}
                    {hasDates && !isValid && (
                        <p className={styles.blocked}>Fix the red items above to send.</p>
                    )}
                    <div className={styles.bottom}>
                        <button type="submit" className={styles.submit} disabled={!isValid || isSending}>
                            {isSending ? 'Sending…' : 'Send request'}
                        </button>
                        <button type="button" className={styles.cancel} onClick={onClose}>Cancel</button>
                    </div>
                </div>
            </form>
        </div>
    )
}