import { useEffect, useState } from 'react'
import StatusBadge from '../components/StatusBadge'
import type { Approval } from '../types'
import { accountLabel, formatDateRange } from '../utils/format'
import { api, toApproval } from '../api/client'
import styles from '../styles/ApprovalsPage.module.css'

type Tab = 'pending' | 'handled'

export default function ApprovalsPage() {
    const [tab, setTab] = useState<Tab>('pending')
    const [requests, setRequests] = useState<Approval[]>([])
    const [isLoading, setIsLoading] = useState(true)
    const [error, setError] = useState<string | null>(null)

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

    // Oldest first, so the requests that have waited longest are at the top.
    const sorted = [...requests].sort((a, b) => a.fromDate.localeCompare(b.fromDate))

    return (
        <>
            <h1 className={styles.title}>Approvals</h1>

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

            <section className={styles.section} role="tabpanel">
                {isLoading ? (
                    <p className={styles.empty}>Loading…</p>
                ) : error ? (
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
                                                {/* TODO: call the API when approve/deny is merged (#29). */}
                                                <button type="button" className={styles.approve} disabled>Approve</button>
                                                <button type="button" className={styles.deny} disabled>Deny</button>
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