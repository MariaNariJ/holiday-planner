import { useState } from 'react'
import BalanceCard from '../components/BalanceCard'
import StatusBadge from '../components/StatusBadge'
import type { HolidayRequest } from '../types'
import { accountLabel, formatDateRange } from '../utils/format'
import styles from '../styles/MyHolidayPage.module.css'
import NewRequestPanel from '../components/NewRequestPanel'

// Sample data until the API is ready
const balance = {
    weeks15Hours: 38.3,
    week6Hours: 14.5,
}

const sampleRequests: HolidayRequest[] = [
    { id: '1', account: 'weeks_1_5', fromDate: '2026-12-29', toDate: '2026-12-30', hours: 15, status: 'pending' },
    { id: '2', account: 'week_6', fromDate: '2027-04-12', toDate: '2027-04-13', hours: 15, status: 'approved' },
    { id: '3', account: 'weeks_1_5', fromDate: '2026-10-02', toDate: '2026-10-02', hours: 7, status: 'approved' },
]

export default function MyHolidayPage() {
    const [requests, setRequests] = useState<HolidayRequest[]>(sampleRequests)
    const [isPanelOpen, setIsPanelOpen] = useState(false)
    // Newest dates first
    const sorted = [...requests].sort((a, b) => b.fromDate.localeCompare(a.fromDate))
    
    function cancelRequest(id: string) {
        if (!window.confirm('Cancel this holiday request?')) return

        // TODO: call the API when it is ready
        setRequests((prev) =>
            prev.map((r) => (r.id === id ? { ...r, status: 'cancelled' } : r)),
        )
    }

    return (
        <>
            <div className={styles.header}>
                <h1>My holiday</h1>
                <button type="button" className={styles.newButton} onClick={() => setIsPanelOpen(true)}>
                    + New request
                </button>
            </div>

            <div className={styles.cards}>
                <BalanceCard
                    variant="weeks15"
                    title="Holiday · weeks 1–5"
                    tag="Holiday Act"
                    hours={balance.weeks15Hours}
                    note="Available now · earning 15.42 h (2.08 days) a month"
                />
                <BalanceCard
                    variant="week6"
                    title="6th holiday week"
                    tag="KL agreement"
                    hours={balance.week6Hours}
                    note="Free to book until 30 Apr 2027"
                />
            </div>

            <section className={styles.section}>
                <h2>My requests</h2>

                {sorted.length === 0 ? (
                    <p className={styles.empty}>You haven't requested any holiday yet.</p>
                ) : (
                    <div className={styles.tableWrap}>
                        <table className={styles.table}>
                            <thead>
                            <tr>
                                <th scope="col" className={styles.colDates}>Dates</th>
                                <th scope="col" className={styles.colType}>Type</th>
                                <th scope="col" className={styles.colHours}>Hours</th>
                                <th scope="col" className={styles.colStatus}>Status</th>
                            </tr>
                            </thead>
                            <tbody>
                            {sorted.map((r) => (
                                <tr key={r.id}>
                                    <td>{formatDateRange(r.fromDate, r.toDate)}</td>
                                    <td>{accountLabel[r.account]}</td>
                                    <td>{r.hours.toFixed(1)} h</td>
                                    <td>
                                        <div className={styles.statusCell}>
                                            <StatusBadge status={r.status} />
                                            {r.status === 'pending' && (
                                                <button
                                                    type="button"
                                                    className={styles.cancelButton}
                                                    onClick={() => cancelRequest(r.id)}
                                                >
                                                    Cancel
                                                </button>
                                            )}
                                        </div>
                                    </td>
                                </tr>
                            ))}
                            </tbody>
                        </table>
                    </div>
                )}
            </section>
            {isPanelOpen && (
                <NewRequestPanel
                    available={{ weeks_1_5: balance.weeks15Hours, week_6: balance.week6Hours }}
                    onClose={() => setIsPanelOpen(false)}
                    onSubmit={(request) => {
                        setRequests((prev) => [...prev, request])
                        setIsPanelOpen(false)
                    }}
                />
            )}
        </>
    )
}