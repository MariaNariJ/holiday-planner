import { useEffect, useState } from 'react'
import { loadLiability } from '../api/liability'
import type { Liability } from '../types'
import { todayIso } from '../utils/requests'
import styles from '../styles/LiabilityPage.module.css'

function hours(n: number): string {
    return `${n.toFixed(2)} h`
}

// Debt is red
function numClass(n: number): string {
    return n < 0 ? `${styles.num} ${styles.negative}` : styles.num
}

export default function LiabilityPage() {
    const [date, setDate] = useState(todayIso())
    const [liability, setLiability] = useState<Liability | null>(null)
    const [error, setError] = useState<string | null>(null)

    useEffect(() => {
        if (!date) return
        let ignore = false

        loadLiability(date)
            .then((l) => {
                if (ignore) return
                setLiability(l)
                setError(null)
            })
            .catch(() => {
                if (!ignore) setError('Could not load the holiday liability. Try again later.')
            })

        // Ignore a late answer
        return () => {
            ignore = true
        }
    }, [date])

    const today = todayIso()

    return (
        <>
            <h1 className={styles.title}>Holiday liability</h1>
            <p className={styles.lead}>Remaining holiday for each employee, in hours. Money is handled by payroll.</p>

            <div className={styles.dateRow}>
                <label>
                    On
                    <input type="date" value={date} onChange={(e) => setDate(e.target.value)} />
                </label>
                {date !== today && (
                    <button type="button" className={styles.todayButton} onClick={() => setDate(today)}>
                        Today
                    </button>
                )}
            </div>

            <section className={styles.card}>
                {error ? (
                    <p className={styles.empty} role="alert">{error}</p>
                ) : !liability ? (
                    <p className={styles.empty}>Loading…</p>
                ) : liability.employees.length === 0 ? (
                    <p className={styles.empty}>No employees yet.</p>
                ) : (
                    <div className={styles.tableWrap}>
                        <table className={styles.table}>
                            <thead>
                            <tr>
                                <th scope="col">Employee</th>
                                <th scope="col" className={styles.num}>Weeks 1–5</th>
                                <th scope="col" className={styles.num}>6th week</th>
                                <th scope="col" className={styles.num}>Total</th>
                            </tr>
                            </thead>
                            <tbody>
                            {liability.employees.map((e) => (
                                <tr key={e.userId}>
                                    <th scope="row">{e.fullName}</th>
                                    <td className={numClass(e.weeks1To5Hours)}>{hours(e.weeks1To5Hours)}</td>
                                    <td className={numClass(e.week6Hours)}>{hours(e.week6Hours)}</td>
                                    <td className={numClass(e.weeks1To5Hours + e.week6Hours)}>
                                        {hours(e.weeks1To5Hours + e.week6Hours)}
                                    </td>
                                </tr>
                            ))}
                            </tbody>
                            <tfoot>
                            <tr className={styles.totalRow}>
                                <th scope="row">Whole company</th>
                                <td className={numClass(liability.totalWeeks1To5Hours)}>{hours(liability.totalWeeks1To5Hours)}</td>
                                <td className={numClass(liability.totalWeek6Hours)}>{hours(liability.totalWeek6Hours)}</td>
                                <td className={numClass(liability.totalWeeks1To5Hours + liability.totalWeek6Hours)}>
                                    {hours(liability.totalWeeks1To5Hours + liability.totalWeek6Hours)}
                                </td>
                            </tr>
                            </tfoot>
                        </table>
                    </div>
                )}
            </section>
        </>
    )
}