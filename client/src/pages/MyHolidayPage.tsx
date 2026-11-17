import { useEffect, useState } from 'react'
import BalanceCard from '../components/BalanceCard'
import StatusBadge from '../components/StatusBadge'
import NewRequestPanel from '../components/NewRequestPanel'
import type { HolidayRequest } from '../types'
import { accountLabel, formatDateRange } from '../utils/format'
import { filterLabels, filterRequests, todayIso, type RequestFilter } from '../utils/requests'
import { api, toHolidayRequest } from '../api/client'
import styles from '../styles/MyHolidayPage.module.css'

// TODO: Replace with the real balance when "See my holiday balance" is built.
const balance = {
    weeks15Hours: 38.3,
    week6Hours: 14.5,
}

// Shown when a filter has no requests, so the user knows why the list is empty
const emptyText: Record<RequestFilter, string> = {
    upcoming: 'You have no upcoming holiday.',
    pending: 'You have no requests waiting for approval.',
    past: 'You have no past holiday.',
    denied: 'None of your requests have been denied.',
    cancelled: 'You have not cancelled any requests.',
    all: "You haven't requested any holiday yet.",
}

export default function MyHolidayPage() {
    const [requests, setRequests] = useState<HolidayRequest[]>([])
    const [isLoading, setIsLoading] = useState(true)
    const [error, setError] = useState<string | null>(null)
    const [isPanelOpen, setIsPanelOpen] = useState(false)
    const [filter, setFilter] = useState<RequestFilter>('upcoming')

    // Only the requests that match the chosen filter, already sorted
    const shown = filterRequests(requests, filter, todayIso())

    // Load my requests from the API when the page opens.
    useEffect(() => {
        api.api
            .holidayRequestsGetMine()
            .then((res) => setRequests(res.data.map(toHolidayRequest)))
            .catch(() => setError('Could not load your requests. Try again later.'))
            .finally(() => setIsLoading(false))
    }, [])

    async function cancelRequest(id: string) {
        if (!window.confirm('Cancel this holiday request?')) return

        try {
            await api.api.holidayRequestsCancel(id)
            // Only update the list after the server has accepted the cancel.
            setRequests((prev) =>
                prev.map((r) => (r.id === id ? { ...r, status: 'cancelled' } : r)),
            )
        } catch {
            window.alert('Could not cancel the request. It may already have been handled by accounting.')
        }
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

                {/* Filter buttons; aria-pressed tells screen readers which one is chosen */}
                <div className={styles.filters} role="group" aria-label="Filter requests">
                    {(Object.keys(filterLabels) as RequestFilter[]).map((key) => (
                        <button
                            key={key}
                            type="button"
                            className={filter === key ? styles.filterActive : styles.filter}
                            aria-pressed={filter === key}
                            onClick={() => setFilter(key)}
                        >
                            {filterLabels[key]}
                        </button>
                    ))}
                </div>

                {isLoading ? (
                    <p className={styles.empty}>Loading…</p>
                ) : error ? (
                    <p className={styles.empty} role="alert">{error}</p>
                ) : shown.length === 0 ? (
                    // No requests at all, or none for this filter
                    <p className={styles.empty}>
                        {requests.length === 0 ? emptyText.all : emptyText[filter]}
                    </p>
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
                            {shown.map((r) => (
                                <tr key={r.id}>
                                    <td>{formatDateRange(r.fromDate, r.toDate)}</td>
                                    <td>{accountLabel[r.account]}</td>
                                    <td>{r.hours.toFixed(2)} h</td>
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
                        // A new request is pending, so show that list right away
                        setFilter('pending')
                        setIsPanelOpen(false)
                    }}
                />
            )}
        </>
    )
}