import { useEffect, useState } from 'react'
import { loadLedger } from '../api/ledger'
import { formatMonth, type Ledger } from '../utils/ledger'
import { todayIso } from '../utils/requests'
import styles from '../styles/Ledger.module.css'

type Account = 'weeks15' | 'week6'

function hours(value: number) {
    return value.toFixed(2)
}

export default function LedgerTable({ userId }: { userId?: string }) {
    const [upTo, setUpTo] = useState(() => todayIso())
    const [account, setAccount] = useState<Account>('weeks15')
    const [ledger, setLedger] = useState<Ledger | null>(null)
    const [error, setError] = useState(false)

    useEffect(() => {
        if (!upTo) return
        let ignore = false

        loadLedger(upTo, userId)
            .then((result) => {
                if (ignore) return
                setLedger(result)
                setError(false)
            })
            .catch(() => {
                if (!ignore) setError(true)
            })

        // Ignore a late answer
        return () => {
            ignore = true
        }
    }, [upTo, userId])

    // Newest month first, like a bank statement
    const rows = ledger ? [...(account === 'weeks15' ? ledger.weeks1To5 : ledger.week6)].reverse() : []

    return (
        <div>
            <div className={styles.controls}>
                <div className={styles.tabs} role="group" aria-label="Account">
                    <button
                        type="button"
                        className={account === 'weeks15' ? styles.tabActive : styles.tab}
                        aria-pressed={account === 'weeks15'}
                        onClick={() => setAccount('weeks15')}
                    >
                        Weeks 1–5
                    </button>
                    <button
                        type="button"
                        className={account === 'week6' ? styles.tabActive : styles.tab}
                        aria-pressed={account === 'week6'}
                        onClick={() => setAccount('week6')}
                    >
                        6th week
                    </button>
                </div>
                <label className={styles.date}>
                    Up to
                    <input type="date" value={upTo} onChange={(e) => setUpTo(e.target.value)} />
                </label>
            </div>

            {error ? (
                <p className={styles.empty} role="alert">Could not load the ledger. Try again later.</p>
            ) : !ledger ? (
                <p className={styles.empty}>Loading…</p>
            ) : rows.length === 0 ? (
                <p className={styles.empty}>No holiday earned yet.</p>
            ) : (
                <div className={styles.tableWrap}>
                    <table className={styles.table}>
                        <thead>
                        <tr>
                            <th scope="col">Month</th>
                            <th scope="col" className={styles.num}>Earned</th>
                            <th scope="col" className={styles.num}>Used</th>
                            <th scope="col" className={styles.num}>Expired</th>
                            <th scope="col" className={styles.num}>Transferred</th>
                            <th scope="col" className={styles.num}>Balance</th>
                        </tr>
                        </thead>
                        <tbody>
                        {rows.map((r) => (
                            <tr key={r.month}>
                                <td>{formatMonth(r.month)}{r.month.slice(0, 7) === upTo.slice(0, 7) ? ' (so far)' : ''}</td>
                                <td className={styles.num}>{hours(r.earned)}</td>
                                <td className={styles.num}>{hours(r.used)}</td>
                                <td className={styles.num}>{hours(r.expired)}</td>
                                <td className={styles.num}>{hours(r.transferred)}</td>
                                <td className={r.balance < 0 ? `${styles.num} ${styles.negative}` : styles.num}>
                                    {hours(r.balance)}
                                </td>
                            </tr>
                        ))}
                        </tbody>
                    </table>
                </div>
            )}

            <p className={styles.hint}>
                All values are hours. Pending requests are not included. The 6th week earned in a year can be used from 1 May the year after.
            </p>
        </div>
    )
}