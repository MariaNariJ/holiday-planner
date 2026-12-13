import { Fragment, useEffect, useState } from 'react'
import { useOutletContext } from 'react-router-dom'
import StatusBadge from '../components/StatusBadge'
import CancellationRequests from '../components/CancellationRequests'
import TransferRequests from '../components/TransferRequests'
import { loadPendingCancellations } from '../api/cancellations'
import { loadPendingTransfers } from '../api/transfers'
import filterStyles from '../styles/MyHolidayPage.module.css'
import type { LayoutContext } from '../components/Layout'
import type { Approval } from '../types'
import { api, toApproval } from '../api/client'
import { accountLabel, formatDate, formatDateRange } from '../utils/format'
import styles from '../styles/ApprovalsPage.module.css'

type Tab = 'pending' | 'handled'
type Decision = 'approve' | 'deny'
type Kind = 'holiday' | 'cancellations' | 'transfers'
type Counts = Record<Kind, number>

const kindLabels: Record<Kind, string> = {
    holiday: 'Holiday',
    cancellations: 'Cancellations',
    transfers: 'Transfers',
}

export default function ApprovalsPage() {
    const [tab, setTab] = useState<Tab>('pending')
    const [requests, setRequests] = useState<Approval[]>([])
    const [isLoading, setIsLoading] = useState(true)
    const [error, setError] = useState<string | null>(null)
    // Request being saved
    const [busyId, setBusyId] = useState<string | null>(null)
    // Pending count in the sidebar
    const { refreshPendingCount } = useOutletContext<LayoutContext>()
    // Tab shown in the table
    const [shownTab, setShownTab] = useState<Tab>('pending')
    // Open details row
    const [openDetailsId, setOpenDetailsId] = useState<string | null>(null)
    // Deny form and its text
    const [denyingId, setDenyingId] = useState<string | null>(null)
    const [reason, setReason] = useState('')

    // Which kind of request is shown
    const [kind, setKind] = useState<Kind>('holiday')
    // Pending count per kind
    const [counts, setCounts] = useState<Counts | null>(null)

    function loadCounts() {
        Promise.all([api.api.approvalsGet({ status: 'pending' }), loadPendingCancellations(), loadPendingTransfers()])
            .then(([res, cancellations, transfers]) =>
                setCounts({ holiday: res.data.length, cancellations: cancellations.length, transfers: transfers.length }),
            )
            .catch(() => setCounts(null))
    }

    // Load the counts once
    useEffect(() => {
        loadCounts()
    }, [])

    // After approve or deny
    function handleDecided() {
        refreshPendingCount()
        loadCounts()
    }

    function changeKind(next: Kind) {
        setKind(next)
        setOpenDetailsId(null)
        setDenyingId(null)
    }

    // Switch tab
    function changeTab(next: Tab) {
        if (next === tab) return
        setTab(next)
        setIsLoading(true)
        setError(null)
        setOpenDetailsId(null)
        setDenyingId(null)
    }

    // Load requests for the tab
    useEffect(() => {
        let ignore = false

        api.api
            .approvalsGet({ status: tab })
            .then((res) => {
                if (ignore) return
                setRequests(res.data.map(toApproval))
                setShownTab(tab)
            })
            .catch(() => {
                if (ignore) return
                setRequests([])
                setShownTab(tab)
                setError('Could not load requests. Try again later.')
            })
            .finally(() => {
                if (!ignore) setIsLoading(false)
            })

        // Ignore old answers
        return () => {
            ignore = true
        }
    }, [tab])

    async function decide(request: Approval, decision: Decision, denyReason?: string) {
        setBusyId(request.id)
        setError(null)

        try {
            if (decision === 'approve') await api.api.approvalsApprove(request.id)
            // undefined = no reason
            else await api.api.approvalsDeny(request.id, { comment: denyReason })

            // Remove from the list
            setRequests((prev) => prev.filter((r) => r.id !== request.id))
        } catch {
            setError('Could not save the decision. The request may already be handled or cancelled.')
            setRequests((prev) => prev.filter((r) => r.id !== request.id))
        } finally {
            setBusyId(null)
            setDenyingId(null)
            setOpenDetailsId(null)
            handleDecided()
        }
    }

    // Has a comment or a reason
    function hasNotes(r: Approval) {
        return Boolean(r.comment || (shownTab === 'handled' && r.decisionComment))
    }

    // Open or close the details row
    function toggleDetails(id: string) {
        const isOpen = openDetailsId === id
        setOpenDetailsId(isOpen ? null : id)
        if (isOpen) setDenyingId(null)
    }

    // Open the deny form
    function startDeny(r: Approval) {
        if (denyingId === r.id) {
            cancelDeny(r)
            return
        }
        setDenyingId(r.id)
        setOpenDetailsId(r.id)
        setReason('')
    }

    // Close the deny form
    function cancelDeny(r: Approval) {
        setDenyingId(null)
        if (!hasNotes(r)) setOpenDetailsId(null)
    }

    // Pending: oldest first
    const sorted = shownTab === 'pending'
        ? [...requests].sort((a, b) => a.fromDate.localeCompare(b.fromDate))
        : requests

    // Number of columns
    const columnCount = shownTab === 'handled' ? 7 : 6

    return (
        <>
            <h1 className={styles.title}>Requests</h1>

            <div className={filterStyles.filters} role="group" aria-label="Type of request">
                {(Object.keys(kindLabels) as Kind[]).map((key) => (
                    <button
                        key={key}
                        type="button"
                        className={kind === key ? filterStyles.filterActive : filterStyles.filter}
                        aria-pressed={kind === key}
                        onClick={() => changeKind(key)}
                    >
                        {kindLabels[key]}
                        {counts && counts[key] > 0 && (
                            <span className={`${styles.count} ${styles.chipCount}`}>{counts[key]}</span>
                        )}
                    </button>
                ))}
            </div>

            <div className={styles.tabs} role="tablist" aria-label="Request status">
                <button
                    type="button"
                    role="tab"
                    aria-selected={tab === 'pending'}
                    className={tab === 'pending' ? styles.tabActive : styles.tab}
                    onClick={() => changeTab('pending')}
                >
                    Pending
                </button>
                <button
                    type="button"
                    role="tab"
                    aria-selected={tab === 'handled'}
                    className={tab === 'handled' ? styles.tabActive : styles.tab}
                    onClick={() => changeTab('handled')}
                >
                    Handled
                </button>
            </div>

            {kind === 'holiday' && (
                <>
                    {/* Error from approve/deny */}
                    {error && !isLoading && requests.length > 0 && (
                        <p className={styles.error} role="alert">{error}</p>
                    )}

                    <section className={`${styles.section} ${isLoading ? styles.loading : ''}`} role="tabpanel" aria-busy={isLoading}>
                        {isLoading && requests.length === 0 ? (
                            <p className={styles.empty}>Loading…</p>
                        ) : error && requests.length === 0 ? (
                            <p className={styles.empty} role="alert">{error}</p>
                        ) : sorted.length === 0 ? (
                            <p className={styles.empty}>
                                {shownTab === 'pending' ? 'No requests are waiting for approval.' : 'No requests have been handled yet.'}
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
                                        {shownTab === 'handled' && <th scope="col">Decided</th>}
                                        <th scope="col">{shownTab === 'pending' ? 'Decision' : 'Status'}</th>
                                        <th scope="col" className={styles.detailsCol}>
                                            <span className={styles.srOnly}>Details</span>
                                        </th>
                                    </tr>
                                    </thead>
                                    <tbody>
                                    {sorted.map((r) => (
                                        // Request and its details
                                        <Fragment key={r.id}>
                                            <tr>
                                                <td className={styles.name}>{r.employeeName}</td>
                                                <td>
                                                    {formatDateRange(r.fromDate, r.toDate)}
                                                    {r.fromTime && r.toTime && (
                                                        <span className={styles.partDay}>{r.fromTime}–{r.toTime}</span>
                                                    )}
                                                </td>
                                                <td>{accountLabel[r.account]}</td>
                                                <td>{r.hours.toFixed(2)} h</td>
                                                {shownTab === 'handled' && <td>{r.decidedAt ? formatDate(r.decidedAt) : '–'}</td>}
                                                <td>
                                                    {shownTab === 'pending' ? (
                                                        <div className={styles.actions}>
                                                            <button
                                                                type="button"
                                                                className={styles.approve}
                                                                disabled={busyId === r.id || isLoading}
                                                                onClick={() => decide(r, 'approve')}
                                                            >
                                                                Approve
                                                            </button>
                                                            <button
                                                                type="button"
                                                                className={denyingId === r.id ? styles.denyActive : styles.deny}
                                                                disabled={busyId === r.id || isLoading}
                                                                aria-expanded={denyingId === r.id}
                                                                onClick={() => startDeny(r)}
                                                            >
                                                                Deny
                                                            </button>
                                                        </div>
                                                    ) : (
                                                        <StatusBadge status={r.status} />
                                                    )}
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

                                            {/* Comment, reason and deny form */}
                                            {openDetailsId === r.id && (
                                                <tr className={styles.detailsRow}>
                                                    <td colSpan={columnCount}>
                                                        <div className={styles.details}>
                                                            {r.comment && (
                                                                <div className={styles.commentBox}>
                                                                    <p className={styles.boxLabel}>Comment from {r.employeeName}</p>
                                                                    <p className={styles.boxText}>{r.comment}</p>
                                                                </div>
                                                            )}

                                                            {shownTab === 'handled' && r.decisionComment && (
                                                                <div className={styles.reasonBox}>
                                                                    <p className={styles.boxLabel}>Reason for denying</p>
                                                                    <p className={styles.boxText}>{r.decisionComment}</p>
                                                                </div>
                                                            )}

                                                            {denyingId === r.id && (
                                                                <form
                                                                    className={styles.reasonBox}
                                                                    onSubmit={(e) => {
                                                                        e.preventDefault()
                                                                        // Only spaces = no reason
                                                                        decide(r, 'deny', reason.trim() || undefined)
                                                                    }}
                                                                    onKeyDown={(e) => {
                                                                        if (e.key === 'Escape') cancelDeny(r)
                                                                    }}
                                                                >
                                                                    <label className={styles.boxLabel} htmlFor={`reason-${r.id}`}>
                                                                        Reason for denying (optional)
                                                                    </label>
                                                                    <textarea
                                                                        id={`reason-${r.id}`}
                                                                        className={styles.denyInput}
                                                                        value={reason}
                                                                        maxLength={500}
                                                                        rows={3}
                                                                        onChange={(e) => setReason(e.target.value)}
                                                                        aria-describedby={`reason-hint-${r.id}`}
                                                                        autoFocus
                                                                    />
                                                                    <p id={`reason-hint-${r.id}`} className={styles.denyHint}>
                                                                        {reason.length} / 500 · {r.employeeName} will see this reason.
                                                                    </p>
                                                                    <div className={styles.actions}>
                                                                        <button type="submit" className={styles.denyConfirm} disabled={busyId === r.id}>
                                                                            {busyId === r.id ? 'Denying…' : 'Deny request'}
                                                                        </button>
                                                                        <button type="button" className={styles.cancelDeny} onClick={() => cancelDeny(r)}>
                                                                            Cancel
                                                                        </button>
                                                                    </div>
                                                                </form>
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
                </>
            )}

            {kind === 'cancellations' && <CancellationRequests key={tab} status={tab} onDecided={handleDecided} />}
            {kind === 'transfers' && <TransferRequests key={tab} status={tab} onDecided={handleDecided} />}
        </>
    )}