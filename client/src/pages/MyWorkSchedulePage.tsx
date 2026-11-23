import { useEffect, useState } from 'react'
import { loadMyWorkSchedules } from '../api/employees'
import type { WorkSchedulePeriod } from '../types'
import WorkScheduleHistory from '../components/WorkScheduleHistory'
import { formatDate } from '../utils/format'
import { weeklyHours } from '../utils/employee'
import { todayIso } from '../utils/requests'
// Same cards as the employee page
import styles from '../styles/EmployeeDetailPage.module.css'

export default function MyWorkSchedulePage() {
    const [periods, setPeriods] = useState<WorkSchedulePeriod[]>([])
    const [isLoading, setIsLoading] = useState(true)
    const [error, setError] = useState<string | null>(null)

    // Load own periods once
    useEffect(() => {
        let ignore = false

        loadMyWorkSchedules()
            .then((list) => {
                if (!ignore) setPeriods(list)
            })
            .catch(() => {
                if (!ignore) setError('Could not load your work schedule. Try again later.')
            })
            .finally(() => {
                if (!ignore) setIsLoading(false)
            })

        // Ignore a late answer
        return () => {
            ignore = true
        }
    }, [])

    // Current and next period
    const current = periods.find((p) => p.isCurrent)
    const today = todayIso()
    const next = periods.filter((p) => p.validFrom > today).at(-1)

    return (
        <>
            <h1 className={styles.title}>My work schedule</h1>
            <p className={styles.lead}>Only accounting or the system owner can change it.</p>

            {isLoading ? (
                <p className={styles.empty}>Loading…</p>
            ) : error ? (
                <p className={styles.empty} role="alert">{error}</p>
            ) : (
                <>
                    {/* Key facts */}
                    <section className={styles.card}>
                        <dl className={`${styles.facts} ${styles.factsFirst}`}>
                            <div className={styles.fact}>
                                <dt>Hours a week now</dt>
                                <dd>{current ? `${Number(weeklyHours(current).toFixed(2))} h` : '—'}</dd>
                            </div>
                            <div className={styles.fact}>
                                <dt>Next change</dt>
                                <dd>{next ? formatDate(next.validFrom) : '—'}</dd>
                            </div>
                        </dl>
                    </section>

                    {/* All periods */}
                    <section className={styles.card}>
                        <h2 className={styles.sectionTitle}>Periods</h2>
                        <WorkScheduleHistory periods={periods} />
                    </section>
                </>
            )}
        </>
    )
}