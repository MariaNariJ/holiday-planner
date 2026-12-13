import { Fragment, useEffect, useState } from 'react'
import BalanceCard from '../components/BalanceCard'
import StatusBadge from '../components/StatusBadge'
import NewRequestPanel from '../components/NewRequestPanel'
import MyTransfers from '../components/MyTransfers'
import type { AccountBalance, Balance, HolidayRequest } from '../types'
import { accountLabel, formatDate, formatDateRange } from '../utils/format'
import { loadMyBalance } from '../api/balance'
import { requestCancellation } from '../api/cancellations'
import { canRequestCancellation, filterLabels, filterRequests, todayIso, type RequestFilter } from '../utils/requests'
import { api, toHolidayRequest } from '../api/client'
import styles from '../styles/MyHolidayPage.module.css'
import { Link } from 'react-router-dom'

function balanceNote(a: AccountBalance): string {
    const parts = [`Earned ${a.earned.toFixed(2)} h`, `used ${a.used.toFixed(2)} h`]
    if (a.pending > 0) parts.push(`pending ${a.pending.toFixed(2)} h`)
    return parts.join(' · ')
}

const emptyText: Record<RequestFilter, string> = {
    upcoming: 'You have no upcoming holiday or requests waiting for approval.',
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
    const [openDetailsId, setOpenDetailsId] = useState<string | null>(null)
    const [balanceDate, setBalanceDate] = useState(todayIso())
    const [balance, setBalance] = useState<Balance | null>(null)
    const [balanceError, setBalanceError] = useState(false)
    // Change it to reload the balance
    const [balanceVersion, setBalanceVersion] = useState(0)

    const today = todayIso()
    const shown = filterRequests(requests, filter, today)

    useEffect(() => {
        api.api
            .holidayRequestsGetMine()
            .then((res) => setRequests(res.data.map(toHolidayRequest)))
            .catch(() => setError('Could not load your requests. Try again later.'))
            .finally(() => setIsLoading(false))
    }, [])

    useEffect(() => {
        if (!balanceDate) return
        let ignore = false

        loadMyBalance(balanceDate)
            .then((b) => {
                if (ignore) return
                setBalance(b)
                setBalanceError(false)
            })
            .catch(() => {
                if (!ignore) setBalanceError(true)
            })

        // Ignore a late answer
        return () => {
            ignore = true
        }
    }, [balanceDate, balanceVersion])

    async function cancelRequest(id: string) {
        if (!window.confirm('Cancel this holiday request?')) return

        try {
            await api.api.holidayRequestsCancel(id)
            setRequests((prev) =>
                prev.map((r) => (r.id === id ? { ...r, status: 'cancelled' } : r)),
            )
            setBalanceVersion((v) => v + 1)
        } catch {
            window.alert('Could not cancel the request. It may already have been handled by accounting.')
        }
    }

    async function askToCancel(id: string) {
        if (!window.confirm('Ask accounting to cancel this approved holiday?')) return

        try {
            await requestCancellation(id)
            // Still approved until accounting decides
            setRequests((prev) =>
                prev.map((r) => (r.id === id ? { ...r, cancellationStatus: 'pending', cancellationReason: null } : r)),
            )
        } catch {
            window.alert('Could not send the cancellation request. The holiday may have started already.')
        }
    }

    function changeFilter(next: RequestFilter) {
        setFilter(next)
        setOpenDetailsId(null)
    }

    function toggleDetails(id: string) {
        setOpenDetailsId((prev) => (prev === id ? null : id))
    }

    function hasNotes(r: HolidayRequest) {
        return Boolean(r.comment || r.decisionComment || (r.cancellationStatus === 'denied' && r.cancellationReason))
    }

    return (
        <>
            <div className={styles.header}>
                <h1>My holiday</h1>
                <button
                    type="button"
                    className={styles.newButton}
                    onClick={() => {
                        setBalanceDate(todayIso())
                        setIsPanelOpen(true)
                    }}
                >
                    + New request
                </button>
            </div>

            <div className={styles.balanceDate}>
                <label>
                    Balance on
                    <input type="date" value={balanceDate} onChange={(e) => setBalanceDate(e.target.value)} />
                </label>
                {balanceDate !== today && (
                    <button type="button" className={styles.filter} onClick={() => setBalanceDate(todayIso())}>
                        Today
                    </button>
                )}
                <Link to="/my-ledger" className={styles.filter}>See month by month →</Link>
            </div>

            {balanceError && <p className={styles.empty} role="alert">Could not load your balance. Try again later.</p>}

            <div className={styles.cards}>
                <BalanceCard
                    variant="weeks15"
                    title="Holiday · weeks 1–5"
                    tag="Holiday Act"
                    hours={balance?.weeks1To5.available ?? null}
                    note={balance ? balanceNote(balance.weeks1To5) : 'Loading…'}
                    expiry={balance?.weeks1To5.nextExpiry ? `Next expiry ${formatDate(balance.weeks1To5.nextExpiry)}` : undefined}
                />
                <BalanceCard
                    variant="week6"
                    title="6th holiday week"
                    tag="KL agreement"
                    hours={balance?.week6.available ?? null}
                    note={balance ? balanceNote(balance.week6) : 'Loading…'}
                    expiry={balance?.week6.nextExpiry ? `Next expiry ${formatDate(balance.week6.nextExpiry)}` : undefined}
                />
            </div>

            <section className={styles.section}>
                <h2>My requests</h2>

                <div className={styles.filters} role="group" aria-label="Filter requests">
                    {(Object.keys(filterLabels) as RequestFilter[]).map((key) => (
                        <button
                            key={key}
                            type="button"
                            className={filter === key ? styles.filterActive : styles.filter}
                            aria-pressed={filter === key}
                            onClick={() => changeFilter(key)}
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
                    <p className={styles.empty}>
                        {requests.length === 0 ? emptyText.all : emptyText[filter]}
                    </p>
                ) : (
                    <div className={styles.tableWrap}>
                        <table className={styles.table}>
                            <thead>
                            <tr>
                                <th scope="col">Dates</th>
                                <th scope="col">Type</th>
                                <th scope="col">Hours</th>
                                <th scope="col">Status</th>
                                <th scope="col" className={styles.colDetails}>
                                    <span className={styles.srOnly}>Details</span>
                                </th>
                            </tr>
                            </thead>
                            <tbody>
                            {shown.map((r) => (
                                <Fragment key={r.id}>
                                    <tr>
                                        <td>
                                            {formatDateRange(r.fromDate, r.toDate)}
                                            {r.fromTime && r.toTime && (
                                                <span className={styles.partDay}>{r.fromTime}–{r.toTime}</span>
                                            )}
                                        </td>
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
                                                {r.status === 'approved' && r.cancellationStatus === 'pending' && (
                                                    <span className={styles.cancelPending}>Cancellation pending</span>
                                                )}
                                                {canRequestCancellation(r, today) && (
                                                    <button
                                                        type="button"
                                                        className={styles.linkButton}
                                                        onClick={() => askToCancel(r.id)}
                                                    >
                                                        Request cancellation
                                                    </button>
                                                )}
                                            </div>
                                        </td>
                                        <td>
                                            {hasNotes(r) && (
                                                <button
                                                    type="button"
                                                    className={styles.detailsButton}
                                                    aria-expanded={openDetailsId === r.id}
                                                    aria-label={openDetailsId === r.id ? 'Hide details' : 'Show details'}
                                                    onClick={() => toggleDetails(r.id)}
                                                >
                                                    <svg className={styles.chevron} viewBox="0 0 24 24" aria-hidden="true">
                                                        <path d="M6 9l6 6 6-6" />
                                                    </svg>
                                                </button>
                                            )}
                                        </td>
                                    </tr>

                                    {openDetailsId === r.id && (
                                        <tr className={styles.detailsRow}>
                                            <td colSpan={5}>
                                                <div className={styles.details}>
                                                    {r.comment && (
                                                        <div className={styles.commentBox}>
                                                            <p className={styles.boxLabel}>Your comment</p>
                                                            <p className={styles.boxText}>{r.comment}</p>
                                                        </div>
                                                    )}
                                                    {r.decisionComment && (
                                                        <div className={styles.reasonBox}>
                                                            <p className={styles.boxLabel}>Reason for denying</p>
                                                            <p className={styles.boxText}>{r.decisionComment}</p>
                                                        </div>
                                                    )}
                                                    {r.cancellationStatus === 'denied' && r.cancellationReason && (
                                                        <div className={styles.reasonBox}>
                                                            <p className={styles.boxLabel}>Cancellation denied</p>
                                                            <p className={styles.boxText}>{r.cancellationReason}</p>
                                                        </div>
                                                    )}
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

            <MyTransfers />

            {isPanelOpen && (
                <NewRequestPanel
                    available={{ weeks_1_5: balance?.weeks1To5.available ?? 0, week_6: balance?.week6.available ?? 0 }}
                    onClose={() => setIsPanelOpen(false)}
                    onSubmit={(request) => {
                        setRequests((prev) => [...prev, request])
                        changeFilter('upcoming')
                        setIsPanelOpen(false)
                        setBalanceVersion((v) => v + 1)
                    }}
                />
            )}
        </>
    )
}