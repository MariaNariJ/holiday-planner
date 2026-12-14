import { Fragment, useEffect, useState } from 'react'
import StatusBadge from './StatusBadge'
import { approveCancellation, denyCancellation, loadHandledCancellations, loadPendingCancellations } from '../api/cancellations'
import type { CancellationRequest } from '../types'
import { accountLabel, formatDate, formatDateRange } from '../utils/format'
import styles from '../styles/ApprovalsPage.module.css'

type Props = {
    status: 'pending' | 'handled'
    onDecided: () => void
}

export default function CancellationRequests({ status, onDecided }: Props) {
    const [items, setItems] = useState<CancellationRequest[]>([])
    const [isLoading, setIsLoading] = useState(true)
    const [error, setError] = useState<string | null>(null)
    const [busyId, setBusyId] = useState<string | null>(null)
    const [denyingId, setDenyingId] = useState<string | null>(null)
    const [reason, setReason] = useState('')

    const isPending = status === 'pending'

    // Load the list for the tab
    useEffect(() => {
        let ignore = false
        const load = isPending ? loadPendingCancellations : loadHandledCancellations
        load()
            .then((list) => {
                if (!ignore) setItems(list)
            })
            .catch(() => {
                if (!ignore) setError('Could not load cancellation requests. Try again later.')
            })
            .finally(() => {
                if (!ignore) setIsLoading(false)
            })
        return () => {
            ignore = true
        }
    }, [isPending])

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
            onDecided()
        }
    }

    const columnCount = isPending ? 5 : 6

    return (
        <section className={styles.section}>
            {isPending && (
                <p className={styles.sectionLead}>Approving cancels the holiday. Denying keeps it approved.</p>
            )}
            {error && <p className={styles.error} role="alert">{error}</p>}

            {isLoading ? (
                <p className={styles.empty}>Loading…</p>
            ) : items.length === 0 ? (
                <p className={styles.empty}>
                    {isPending ? 'No cancellation requests are waiting.' : 'No cancellation requests have been handled yet.'}
                </p>
            ) : (
                <div className={styles.tableWrap}>
                    <table className={styles.table}>
                        <thead>
                        <tr>
                            <th scope="col">Employee</th>
                            <th scope="col">Dates</th>
                            <th scope="col">Type</th>
                            <th scope="col">Hours</th>
                            {!isPending && <th scope="col">Decided</th>}
                            <th scope="col">{isPending ? 'Decision' : 'Status'}</th>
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
                                    {!isPending && <td>{c.decidedAt ? formatDate(c.decidedAt) : '–'}</td>}
                                    <td>
                                        {isPending ? (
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
                                        ) : (
                                            <StatusBadge status={c.status} />
                                        )}
                                    </td>
                                </tr>

                                {/* Deny form */}
                                {isPending && denyingId === c.id && (
                                    <tr className={styles.detailsRow}>
                                        <td colSpan={columnCount}>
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

                                {/* Reason after a deny */}
                                {!isPending && c.decisionComment && (
                                    <tr className={styles.detailsRow}>
                                        <td colSpan={columnCount}>
                                            <div className={styles.reasonBox}>
                                                <p className={styles.boxLabel}>Reason for denying</p>
                                                <p className={styles.boxText}>{c.decisionComment}</p>
                                            </div>
                                        </td>
                                    </tr>
                                )}
                            </Fragment>
                        ))}
                        </tbody>
                    </table>
                </div>
            )}
        </section>
    )
}