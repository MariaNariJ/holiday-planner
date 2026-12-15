import { Fragment, useEffect, useState, type FormEvent } from 'react'
import StatusBadge from './StatusBadge'
import { loadMyTransfers, requestTransfer, type TransferRequest } from '../api/transfers'
import { accountLabel, formatDate } from '../utils/format'
import type { Account } from '../types'
import approvals from '../styles/ApprovalsPage.module.css'
import page from '../styles/MyHolidayPage.module.css'
import styles from '../styles/MyTransfers.module.css'
import { api, readServerErrors } from '../api/client'

export default function MyTransfers() {
    const [items, setItems] = useState<TransferRequest[]>([])
    const [account, setAccount] = useState<Account>('weeks_1_5')
    const [hours, setHours] = useState('')
    const [error, setError] = useState<string | null>(null)
    const [isSending, setIsSending] = useState(false)
    // Row with open details
    const [openId, setOpenId] = useState<string | null>(null)

    const pendingCount = items.filter((t) => t.status === 'pending').length
    const [maxTransferDays, setMaxTransferDays] = useState<number | null>(null)

    useEffect(() => {
        let ignore = false
        loadMyTransfers()
            .then((list) => {
                if (!ignore) setItems(list)
            })
            .catch(() => {
                if (!ignore) setError('Could not load your transfer requests. Try again later.')
            })
        return () => {
            ignore = true
        }
    }, [])
    useEffect(() => {
        api.api.holidayRulesGetAll()
            .then((res) => {
                const rule = res.data.find(
                    (r) => r.key === 'max_transfer_days' && r.isCurrent
                )
                setMaxTransferDays(rule?.value ?? null)
            })
            .catch(() => {
                setError('Could not load transfer rules.')
            })
    }, [])
    async function handleSubmit(event: FormEvent) {
        event.preventDefault()
        setError(null)
        setIsSending(true)
        try {
            const created = await requestTransfer(account, Number(hours))
            // Newest first
            setItems((prev) => [created, ...prev])
            setHours('')
        } catch (e) {
            // The server checks the rules
            setError(readServerErrors(e).join(' '))
        } finally {
            setIsSending(false)
        }
    }

    return (
        <details className={approvals.cancellations}>
            <summary>
                <span className={approvals.sectionTitle}>
                    Transfer holiday to next year
                    {pendingCount > 0 && <span className={approvals.count}>{pendingCount}</span>}
                </span>
                <svg className={approvals.chevron} viewBox="0 0 24 24" aria-hidden="true">
                    <path d="M6 9l6 6 6-6" />
                </svg>
            </summary>

            <div className={approvals.cancellationsBody}>
                <p className={approvals.sectionLead}>
                    Unused holiday can be transferred according to the applicable holiday rules and deadlines. Accounting decides.
                </p>

                {maxTransferDays === 0 && (
                    <p className={approvals.sectionLead}>
                        Transfers of unused holiday are currently disabled.
                    </p>
                )}
                <form className={styles.form} onSubmit={handleSubmit}>
                    <label className={styles.field}>
                        Holiday
                        <select value={account} onChange={(e) => setAccount(e.target.value as Account)}>
                            <option value="weeks_1_5">{accountLabel.weeks_1_5}</option>
                            <option value="week_6">{accountLabel.week_6}</option>
                        </select>
                    </label>
                    <label className={styles.field}>
                        Hours
                        <input
                            type="number"
                            min="0.01"
                            step="0.01"
                            value={hours}
                            onChange={(e) => setHours(e.target.value)}
                            required
                        />
                    </label>
                    <button type="submit" className={approvals.approve} disabled={isSending || maxTransferDays === null || maxTransferDays <= 0}>
                        {isSending ? 'Sending…' : 'Request transfer'}
                    </button>
                </form>

                {error && <p className={approvals.error} role="alert">{error}</p>}

                {items.length === 0 ? (
                    <p className={approvals.empty}>You have not asked to transfer any holiday.</p>
                ) : (
                    <div className={page.tableWrap}>
                        <table className={page.table}>
                            <thead>
                            <tr>
                                <th scope="col">Type</th>
                                <th scope="col">Hours</th>
                                <th scope="col">Would expire</th>
                                <th scope="col">Status</th>
                                <th scope="col" className={page.colDetails}>
                                    <span className={page.srOnly}>Details</span>
                                </th>
                            </tr>
                            </thead>
                            <tbody>
                            {items.map((t) => (
                                <Fragment key={t.id}>
                                    <tr>
                                        <td>{accountLabel[t.account]}</td>
                                        <td>{t.hours.toFixed(2)} h</td>
                                        <td>{formatDate(t.expiresOn)}</td>
                                        <td><StatusBadge status={t.status} /></td>
                                        <td>
                                            {t.decisionComment && (
                                                <button
                                                    type="button"
                                                    className={page.detailsButton}
                                                    aria-expanded={openId === t.id}
                                                    aria-label={openId === t.id ? 'Hide details' : 'Show details'}
                                                    onClick={() => setOpenId(openId === t.id ? null : t.id)}
                                                >
                                                    <svg className={page.chevron} viewBox="0 0 24 24" aria-hidden="true">
                                                        <path d="M6 9l6 6 6-6" />
                                                    </svg>
                                                </button>
                                            )}
                                        </td>
                                    </tr>

                                    {/* Reason for denying */}
                                    {openId === t.id && (
                                        <tr className={page.detailsRow}>
                                            <td colSpan={5}>
                                                <div className={page.details}>
                                                    <div className={page.reasonBox}>
                                                        <p className={page.boxLabel}>Reason for denying</p>
                                                        <p className={page.boxText}>{t.decisionComment}</p>
                                                    </div>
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
            </div>
        </details>
    )
}