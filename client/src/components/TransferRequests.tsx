import { Fragment, useEffect, useState } from 'react'
import StatusBadge from './StatusBadge'
import { approveTransfer, denyTransfer, loadHandledTransfers, loadPendingTransfers, type TransferRequest } from '../api/transfers'
import { readServerErrors } from '../api/client'
import { accountLabel, formatDate } from '../utils/format'
import styles from '../styles/ApprovalsPage.module.css'

type Props = {
    status: 'pending' | 'handled'
    onDecided: () => void
}

export default function TransferRequests({ status, onDecided }: Props) {
    const [items, setItems] = useState<TransferRequest[]>([])
    const [isLoading, setIsLoading] = useState(true)
    const [error, setError] = useState<string | null>(null)
    const [busyId, setBusyId] = useState<string | null>(null)
    const [denyingId, setDenyingId] = useState<string | null>(null)
    const [reason, setReason] = useState('')

    const isPending = status === 'pending'

    // Load the list for the tab
    useEffect(() => {
        let ignore = false
        const load = isPending ? loadPendingTransfers : loadHandledTransfers
        load()
            .then((list) => {
                if (!ignore) setItems(list)
            })
            .catch(() => {
                if (!ignore) setError('Could not load transfer requests. Try again later.')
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
            if (approve) await approveTransfer(id)
            else await denyTransfer(id, reason.trim() || undefined)
            // Remove only on success
            setItems((prev) => prev.filter((t) => t.id !== id))
            setDenyingId(null)
            setReason('')
            onDecided()
        } catch (e) {
            setError(readServerErrors(e).join(' '))
        } finally {
            setBusyId(null)
        }
    }

    const columnCount = isPending ? 5 : 6

    return (
        <section className={styles.section}>
            {error && <p className={styles.error} role="alert">{error}</p>}

            {isLoading ? (
                <p className={styles.empty}>Loading…</p>
            ) : items.length === 0 ? (
                <p className={styles.empty}>
                    {isPending ? 'No transfer requests are waiting.' : 'No transfer requests have been handled yet.'}
                </p>
            ) : (
                <div className={styles.tableWrap}>
                    <table className={styles.table}>
                        <thead>
                        <tr>
                            <th scope="col">Employee</th>
                            <th scope="col">Type</th>
                            <th scope="col">Hours</th>
                            <th scope="col">Would expire</th>
                            {!isPending && <th scope="col">Decided</th>}
                            <th scope="col">{isPending ? 'Decision' : 'Status'}</th>
                        </tr>
                        </thead>
                        <tbody>
                        {items.map((t) => (
                            <Fragment key={t.id}>
                                <tr>
                                    <td className={styles.name}>{t.employeeName}</td>
                                    <td>{accountLabel[t.account]}</td>
                                    <td>{t.hours.toFixed(2)} h</td>
                                    <td>{formatDate(t.expiresOn)}</td>
                                    {!isPending && <td>{t.decidedAt ? formatDate(t.decidedAt) : '–'}</td>}
                                    <td>
                                        {isPending ? (
                                            <div className={styles.actions}>
                                                <button
                                                    type="button"
                                                    className={styles.approve}
                                                    disabled={busyId === t.id}
                                                    onClick={() => decide(t.id, true)}
                                                >
                                                    Approve
                                                </button>
                                                <button
                                                    type="button"
                                                    className={denyingId === t.id ? styles.denyActive : styles.deny}
                                                    disabled={busyId === t.id}
                                                    aria-expanded={denyingId === t.id}
                                                    onClick={() => {
                                                        setDenyingId(denyingId === t.id ? null : t.id)
                                                        setReason('')
                                                    }}
                                                >
                                                    Deny
                                                </button>
                                            </div>
                                        ) : (
                                            <StatusBadge status={t.status} />
                                        )}
                                    </td>
                                </tr>

                                {/* Deny form */}
                                {isPending && denyingId === t.id && (
                                    <tr className={styles.detailsRow}>
                                        <td colSpan={columnCount}>
                                            <form
                                                className={styles.reasonBox}
                                                onSubmit={(e) => {
                                                    e.preventDefault()
                                                    decide(t.id, false)
                                                }}
                                            >
                                                <label className={styles.boxLabel} htmlFor={`transfer-reason-${t.id}`}>
                                                    Reason for denying (optional)
                                                </label>
                                                <textarea
                                                    id={`transfer-reason-${t.id}`}
                                                    className={styles.denyInput}
                                                    value={reason}
                                                    maxLength={500}
                                                    rows={3}
                                                    onChange={(e) => setReason(e.target.value)}
                                                    autoFocus
                                                />
                                                <p className={styles.denyHint}>
                                                    {reason.length} / 500 · {t.employeeName} will see this reason.
                                                </p>
                                                <div className={styles.actions}>
                                                    <button type="submit" className={styles.denyConfirm} disabled={busyId === t.id}>
                                                        {busyId === t.id ? 'Denying…' : 'Deny transfer'}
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
                                {!isPending && t.decisionComment && (
                                    <tr className={styles.detailsRow}>
                                        <td colSpan={columnCount}>
                                            <div className={styles.reasonBox}>
                                                <p className={styles.boxLabel}>Reason for denying</p>
                                                <p className={styles.boxText}>{t.decisionComment}</p>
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