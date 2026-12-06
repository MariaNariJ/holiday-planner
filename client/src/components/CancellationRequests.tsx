import { Fragment, useEffect, useState } from 'react'
import { useOutletContext } from 'react-router-dom'
import type { LayoutContext } from './Layout'
import { approveCancellation, denyCancellation, loadPendingCancellations } from '../api/cancellations'
import type { CancellationRequest } from '../types'
import { accountLabel, formatDateRange } from '../utils/format'
import styles from '../styles/ApprovalsPage.module.css'

export default function CancellationRequests() {
    const [items, setItems] = useState<CancellationRequest[]>([])
    const [error, setError] = useState<string | null>(null)
    const [busyId, setBusyId] = useState<string | null>(null)
    const [denyingId, setDenyingId] = useState<string | null>(null)
    const [reason, setReason] = useState('')
    // Count in sidebar
    const { refreshPendingCount } = useOutletContext<LayoutContext>()

    useEffect(() => {
        let ignore = false
        loadPendingCancellations()
            .then((list) => {
                if (!ignore) setItems(list)
            })
            .catch(() => {
                if (!ignore) setError('Could not load cancellation requests. Try again later.')
            })
        return () => {
            ignore = true
        }
    }, [])

    async function decide(id: string, approve: boolean) {
        setBusyId(id)
        setError(null)
        try {
            if (approve) await approveCancellation(id)
            else await denyCancellation(id, reason.trim() || undefined)
        } catch {
            setError('Could not save the decision. The holiday may have started already.')
        } finally {
            setItems((prev) => prev.filter((c) => c.id !== id))
            setBusyId(null)
            setDenyingId(null)
            setReason('')
            refreshPendingCount()
        }
    }
    return (
        <details className={styles.cancellations}>
            <summary>
                <span className={styles.sectionTitle}>
                    Cancellation requests
                    {items.length > 0 && <span className={styles.count}>{items.length}</span>}
                </span>
                <svg className={styles.chevron} viewBox="0 0 24 24" aria-hidden="true">
                    <path d="M6 9l6 6 6-6" />
                </svg>
            </summary>

            <div className={styles.cancellationsBody}>
                <p className={styles.sectionLead}>Approving cancels the holiday. Denying keeps it approved.</p>
                {error && <p className={styles.error} role="alert">{error}</p>}

            {items.length === 0 && !error && (
                <p className={styles.empty}>No cancellation requests.</p>
            )}

            {items.length > 0 && (
                <div className={styles.tableWrap}>
                    <table className={styles.table}>
                        <thead>
                        <tr>
                            <th scope="col">Employee</th>
                            <th scope="col">Dates</th>
                            <th scope="col">Type</th>
                            <th scope="col">Hours</th>
                            <th scope="col">Decision</th>
                        </tr>
                        </thead>
                        <tbody>
                        {items.map((c) => (
                            <Fragment key={c.id}>
                                <tr>
                                    <td className={styles.name}>{c.employeeName}</td>
                                    <td>{formatDateRange(c.fromDate, c.toDate)}</td>
                                    <td>{accountLabel[c.account]}</td>
                                    <td>{c.hours.toFixed(2)} h</td>
                                    <td>
                                        <div className={styles.actions}>
                                            <button
                                                type="button"
                                                className={styles.approve}
                                                disabled={busyId === c.id}
                                                onClick={() => decide(c.id, true)}
                                            >
                                                Approve
                                            </button>
                                            <button
                                                type="button"
                                                className={denyingId === c.id ? styles.denyActive : styles.deny}
                                                disabled={busyId === c.id}
                                                aria-expanded={denyingId === c.id}
                                                onClick={() => {
                                                    setDenyingId(denyingId === c.id ? null : c.id)
                                                    setReason('')
                                                }}
                                            >
                                                Deny
                                            </button>
                                        </div>
                                    </td>
                                </tr>

                                {denyingId === c.id && (
                                    <tr className={styles.detailsRow}>
                                        <td colSpan={5}>
                                            <form
                                                className={styles.reasonBox}
                                                onSubmit={(e) => {
                                                    e.preventDefault()
                                                    decide(c.id, false)
                                                }}
                                            >
                                                <label className={styles.boxLabel} htmlFor={`cancel-reason-${c.id}`}>
                                                    Reason for denying (optional)
                                                </label>
                                                <textarea
                                                    id={`cancel-reason-${c.id}`}
                                                    className={styles.denyInput}
                                                    value={reason}
                                                    maxLength={500}
                                                    rows={3}
                                                    onChange={(e) => setReason(e.target.value)}
                                                    autoFocus
                                                />
                                                <p className={styles.denyHint}>
                                                    {reason.length} / 500 · {c.employeeName} will see this reason.
                                                </p>
                                                <div className={styles.actions}>
                                                    <button type="submit" className={styles.denyConfirm} disabled={busyId === c.id}>
                                                        {busyId === c.id ? 'Denying…' : 'Deny cancellation'}
                                                    </button>
                                                    <button type="button" className={styles.cancelDeny} onClick={() => setDenyingId(null)}>
                                                        Cancel
                                                    </button>
                                                </div>
                                            </form>
                                        </td>
                                    </tr>
                                )}
                            </Fragment>
                        ))}
                        </tbody>
                    </table>
                </div>
            )}
            </div>
        </details>
    )
}