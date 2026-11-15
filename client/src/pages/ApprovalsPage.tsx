import { useEffect, useState } from 'react'
import StatusBadge from '../components/StatusBadge'
import type { Approval } from '../types'
import { accountLabel, formatDateRange } from '../utils/format'
import { api, toApproval } from '../api/client'
import styles from '../styles/ApprovalsPage.module.css'

type Tab = 'pending' | 'handled'
type Decision = 'approve' | 'deny'

export default function ApprovalsPage() {
    const [tab, setTab] = useState<Tab>('pending')
    const [requests, setRequests] = useState<Approval[]>([])
    const [isLoading, setIsLoading] = useState(true)
    const [error, setError] = useState<string | null>(null)
    // Id of the request being approved or denied right now, so its buttons are disabled.
    const [busyId, setBusyId] = useState<string | null>(null)

    // Load the requests for the chosen tab every time the tab changes.
    useEffect(() => {
        let ignore = false
        setIsLoading(true)
        setError(null)

        api.api
            .approvalsGet({ status: tab })
            .then((res) => {
                if (!ignore) setRequests(res.data.map(toApproval))
            })
            .catch(() => {
                if (!ignore) setError('Could not load requests. Try again later.')
            })
            .finally(() => {
                if (!ignore) setIsLoading(false)
            })

        // If the user switches tab before the answer arrives, ignore the old answer.
        return () => {
            ignore = true
        }
    }, [tab])

    async function decide(request: Approval, decision: Decision) {
        if (decision === 'deny' && !window.confirm(`Deny ${request.employeeName}'s request?`)) return

        setBusyId(request.id)
        setError(null)

        try {
            if (decision === 'approve') await api.api.approvalsApprove(request.id)
            else await api.api.approvalsDeny(request.id)

            // The request is no longer pending, so it leaves this list.
            setRequests((prev) => prev.filter((r) => r.id !== request.id))
        } catch {
            // 404 or 409: someone else may have handled or cancelled it. Reload to show the truth.
            setError('Could not save the decision. The request may already be handled or cancelled.')
            setRequests((prev) => prev.filter((r) => r.id !== request.id))
        } finally {
            setBusyId(null)
        }
    }

    // Pending: oldest first, so the longest-waiting requests are on top.
    // Handled: keep the server's order.
    const sorted = tab === 'pending'
        ? [...requests].sort((a, b) => a.fromDate.localeCompare(b.fromDate))
        : requests

    return (
        <>
            <h1 className={styles.title}>Absence requests</h1>

            <div className={styles.tabs} role="tablist" aria-label="Request status">
                <button
                    type="button"
                    role="tab"
                    aria-selected={tab === 'pending'}
                    className={tab === 'pending' ? styles.tabActive : styles.tab}
                    onClick={() => setTab('pending')}
                >
                    Pending
                </button>
                <button
                    type="button"
                    role="tab"
                    aria-selected={tab === 'handled'}
                    className={tab === 'handled' ? styles.tabActive : styles.tab}
                    onClick={() => setTab('handled')}
                >
                    Handled
                </button>
            </div>

            {/* An error from approve/deny is shown above the list, so the list stays visible */}
            {error && !isLoading && requests.length > 0 && (
                <p className={styles.error} role="alert">{error}</p>
            )}

            <section className={styles.section} role="tabpanel">
                {isLoading ? (
                    <p className={styles.empty}>Loading…</p>
                ) : error && requests.length === 0 ? (
                    <p className={styles.empty} role="alert">{error}</p>
                ) : sorted.length === 0 ? (
                    <p className={styles.empty}>
                        {tab === 'pending' ? 'No requests are waiting for approval.' : 'No requests have been handled yet.'}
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
                                <th scope="col">{tab === 'pending' ? 'Decision' : 'Status'}</th>
                            </tr>
                            </thead>
                            <tbody>
                            {sorted.map((r) => (
                                <tr key={r.id}>
                                    <td>
                                        <span className={styles.name}>{r.employeeName}</span>
                                        {r.comment && <span className={styles.comment}>{r.comment}</span>}
                                    </td>
                                    <td>{formatDateRange(r.fromDate, r.toDate)}</td>
                                    <td>{accountLabel[r.account]}</td>
                                    <td>{r.hours.toFixed(1)} h</td>
                                    <td>
                                        {tab === 'pending' ? (
                                            <div className={styles.actions}>
                                                <button
                                                    type="button"
                                                    className={styles.approve}
                                                    disabled={busyId === r.id}
                                                    onClick={() => decide(r, 'approve')}
                                                >
                                                    Approve
                                                </button>
                                                <button
                                                    type="button"
                                                    className={styles.deny}
                                                    disabled={busyId === r.id}
                                                    onClick={() => decide(r, 'deny')}
                                                >
                                                    Deny
                                                </button>
                                            </div>
                                        ) : (
                                            <StatusBadge status={r.status} />
                                        )}
                                    </td>
                                </tr>
                            ))}
                            </tbody>
                        </table>
                    </div>
                )}
            </section>
        </>
    )
}