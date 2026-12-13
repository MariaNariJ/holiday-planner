import { Fragment, useEffect, useState } from 'react'
import { useOutletContext } from 'react-router-dom'
import type { LayoutContext } from './Layout'
import { approveTransfer, denyTransfer, loadPendingTransfers, type TransferRequest } from '../api/transfers'
import { readServerErrors } from '../api/client'
import { accountLabel, formatDate } from '../utils/format'
import styles from '../styles/ApprovalsPage.module.css'

export default function TransferRequests() {
    const [items, setItems] = useState<TransferRequest[]>([])
    const [error, setError] = useState<string | null>(null)
    const [busyId, setBusyId] = useState<string | null>(null)
    const [denyingId, setDenyingId] = useState<string | null>(null)
    const [reason, setReason] = useState('')
    // Count in sidebar
    const { refreshPendingCount } = useOutletContext<LayoutContext>()

    useEffect(() => {
        let ignore = false
        loadPendingTransfers()
            .then((list) => {
                if (!ignore) setItems(list)
            })
            .catch(() => {
                if (!ignore) setError('Could not load transfer requests. Try again later.')
            })
        return () => {
            ignore = true
        }
    }, [])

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
            refreshPendingCount()
        } catch (e) {
            setError(readServerErrors(e).join(' '))
        } finally {
            setBusyId(null)
        }
    }

    return (
        <details className={styles.cancellations}>
            <summary>
                <span className={styles.sectionTitle}>
                    Transfer requests
                    {items.length > 0 && <span className={styles.count}>{items.length}</span>}
                </span>
                <svg className={styles.chevron} viewBox="0 0 24 24" aria-hidden="true">
                    <path d="M6 9l6 6 6-6" />
                </svg>
            </summary>

            <div className={styles.cancellationsBody}>
                <p className={styles.sectionLead}>Approving moves the hours to next year. Denying leaves them as they are.</p>
                {error && <p className={styles.error} role="alert">{error}</p>}

                {items.length === 0 && !error && (
                    <p className={styles.empty}>No transfer requests.</p>
                )}

                {items.length > 0 && (
                    <div className={styles.tableWrap}>
                        <table className={styles.table}>
                            <thead>
                            <tr>
                                <th scope="col">Employee</th>
                                <th scope="col">Type</th>
                                <th scope="col">Hours</th>
                                <th scope="col">Would expire</th>
                                <th scope="col">Decision</th>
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
                                        <td>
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
                                        </td>
                                    </tr>

                                    {denyingId === t.id && (
                                        <tr className={styles.detailsRow}>
                                            <td colSpan={5}>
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