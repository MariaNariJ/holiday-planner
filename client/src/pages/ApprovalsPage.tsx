import { Fragment, useEffect, useState } from 'react'
import StatusBadge from '../components/StatusBadge'
import type { Approval } from '../types'
import { api, toApproval } from '../api/client'
import styles from '../styles/ApprovalsPage.module.css'
import { useOutletContext } from 'react-router-dom'
import type { LayoutContext } from '../components/Layout'
import { accountLabel, formatDate, formatDateRange } from '../utils/format'

type Tab = 'pending' | 'handled'
type Decision = 'approve' | 'deny'

export default function ApprovalsPage() {
    const [tab, setTab] = useState<Tab>('pending')
    const [requests, setRequests] = useState<Approval[]>([])
    const [isLoading, setIsLoading] = useState(true)
    const [error, setError] = useState<string | null>(null)
    // Id of the request being approved or denied right now, so its buttons are disabled.
    const [busyId, setBusyId] = useState<string | null>(null)
    // Lets us update the pending count in the sidebar
    const { refreshPendingCount } = useOutletContext<LayoutContext>()
    // The tab the rows on screen belong to; changes only when its data has arrived
    const [shownTab, setShownTab] = useState<Tab>('pending')
    // Which request's comment is folded out; only one at a time
    const [openCommentId, setOpenCommentId] = useState<string | null>(null)
    // Which request is being denied right now, and the reason being typed
    const [denyingId, setDenyingId] = useState<string | null>(null)
    const [reason, setReason] = useState('')
    // Which deny reason is folded out
    const [openReasonId, setOpenReasonId] = useState<string | null>(null)

    // Switching tab starts a new load, so we set loading here instead of in the effect
    function changeTab(next: Tab) {
        if (next === tab) return
        setTab(next)
        setIsLoading(true)
        setError(null)
        setOpenCommentId(null)
        setDenyingId(null)
        setOpenReasonId(null)
    }
    // Load the requests for the chosen tab every time the tab changes.
    useEffect(() => {
        let ignore = false

        api.api
            .approvalsGet({ status: tab })
            .then((res) => {
                if (ignore) return
                // Both updates happen in the same render, so rows and headers swap together
                setRequests(res.data.map(toApproval))
                setShownTab(tab)
            })
            .catch(() => {
                if (ignore) return
                // Clear old rows so we don't show the other tab's data under an error
                setRequests([])
                setShownTab(tab)
                setError('Could not load requests. Try again later.')
            })
            .finally(() => {
                if (!ignore) setIsLoading(false)
            })

        // If the user switches tab before the answer arrives, ignore the old answer.
        return () => {
            ignore = true
        }
    }, [tab])
    
    async function decide(request: Approval, decision: Decision, denyReason?: string) {
        setBusyId(request.id)
        setError(null)

        try {
            if (decision === 'approve') await api.api.approvalsApprove(request.id)
            // The reason is optional; undefined means no reason
            else await api.api.approvalsDeny(request.id, { comment: denyReason })

            // The request is no longer pending, so it leaves this list.
            setRequests((prev) => prev.filter((r) => r.id !== request.id))
        } catch {
            // 404 or 409: someone else may have handled or cancelled it.
            setError('Could not save the decision. The request may already be handled or cancelled.')
            setRequests((prev) => prev.filter((r) => r.id !== request.id))
        } finally {
            setBusyId(null)
            setDenyingId(null)
            refreshPendingCount()
        }
    }
    // Opens the deny row under a request with an empty reason; clicking again closes it
    function startDeny(id: string) {
        setDenyingId((prev) => (prev === id ? null : id))
        setReason('')
    }
    // Pending: oldest first, so the longest-waiting requests are on top.
    // Handled: keep the server's order.
    const sorted = shownTab === 'pending'
        ? [...requests].sort((a, b) => a.fromDate.localeCompare(b.fromDate))
        : requests
    
    // The folded-out row spans every column; Handled has one more (Decided)
    const columnCount = shownTab === 'handled' ? 6 : 5

    function toggleComment(id: string) {
        setOpenCommentId((prev) => (prev === id ? null : id))
    }
    function toggleReason(id: string) {
        setOpenReasonId((prev) => (prev === id ? null : id))
    }

    return (
        <>
            <h1 className={styles.title}>Absence requests</h1>

            {/* Tab buttons use tab, so the underline moves at once when clicked */}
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

            {/* An error from approve/deny is shown above the list, so the list stays visible */}
            {error && !isLoading && requests.length > 0 && (
                <p className={styles.error} role="alert">{error}</p>
            )}

            {/* Faded while the next tab loads, instead of being replaced by "Loading…" */}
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
                            </tr>
                            </thead>
                            <tbody>
                            {sorted.map((r) => (
                                // Fragment lets one request render two rows: the request and its comment
                                <Fragment key={r.id}>
                                    <tr>
                                        <td>
                                            <span className={styles.name}>{r.employeeName}</span>
                                            {r.comment && (
                                                <button
                                                    type="button"
                                                    className={styles.noteButton}
                                                    aria-expanded={openCommentId === r.id}
                                                    onClick={() => toggleComment(r.id)}
                                                >
                                                    <svg className={styles.noteIcon} viewBox="0 0 24 24" aria-hidden="true">
                                                        <path d="M4 5h16v11H9l-5 4z" />
                                                    </svg>
                                                    {openCommentId === r.id ? 'Hide comment' : 'Show comment'}
                                                </button>
                                            )}
                                        </td>
                                        <td>{formatDateRange(r.fromDate, r.toDate)}</td>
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
                                                        className={styles.deny}
                                                        disabled={busyId === r.id || isLoading}
                                                        aria-expanded={denyingId === r.id}
                                                        onClick={() => startDeny(r.id)}
                                                    >
                                                        Deny
                                                    </button>
                                                </div>
                                            ) : (
                                                <div className={styles.statusCell}>
                                                    <StatusBadge status={r.status} />
                                                    {r.decisionComment && (
                                                        <button
                                                            type="button"
                                                            className={styles.noteButton}
                                                            aria-expanded={openReasonId === r.id}
                                                            onClick={() => toggleReason(r.id)}
                                                        >
                                                            <svg className={styles.noteIcon} viewBox="0 0 24 24" aria-hidden="true">
                                                                <path d="M4 5h16v11H9l-5 4z" />
                                                            </svg>
                                                            {openReasonId === r.id ? 'Hide reason' : 'Show reason'}
                                                        </button>
                                                    )}
                                                </div>
                                            )}
                                        </td>
                                    </tr>

                                    {/* The comment row, only while it is folded out */}
                                    {openCommentId === r.id && r.comment && (
                                        <tr className={styles.noteRow}>
                                            <td colSpan={columnCount}>
                                                <p className={styles.note}>{r.comment}</p>
                                            </td>
                                        </tr>
                                    )}

                                    {/* Deny reason, only while folded out */}
                                    {openReasonId === r.id && r.decisionComment && (
                                        <tr className={styles.noteRow}>
                                            <td colSpan={columnCount}>
                                                <p className={`${styles.note} ${styles.reason}`}>
                                                    <span className={styles.noteLabel}>Reason for denying:</span> {r.decisionComment}
                                                </p>
                                            </td>
                                        </tr>
                                    )}

                                    {/* The deny row, where the accountant can give a reason */}
                                    {denyingId === r.id && (
                                        <tr className={styles.noteRow}>
                                            <td colSpan={columnCount}>
                                                <form
                                                    className={styles.denyForm}
                                                    onSubmit={(e) => {
                                                        e.preventDefault()
                                                        // An empty or whitespace-only reason counts as no reason
                                                        decide(r, 'deny', reason.trim() || undefined)
                                                    }}
                                                    onKeyDown={(e) => {
                                                        if (e.key === 'Escape') setDenyingId(null)
                                                    }}
                                                >
                                                    <label className={styles.denyLabel} htmlFor={`reason-${r.id}`}>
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
            </section>
        </>
    )
}