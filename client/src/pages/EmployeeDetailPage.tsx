import { useEffect, useState } from 'react'
import { Link, useParams } from 'react-router-dom'
import { loadEmployee, loadWorkSchedules } from '../api/employees'
import type { Employee, Role, WorkSchedulePeriod } from '../types'
import { formatDate } from '../utils/format'
import { weeklyHours } from '../utils/employee'
import { todayIso } from '../utils/requests'
import styles from '../styles/EmployeeDetailPage.module.css'
import WorkScheduleHistory from '../components/WorkScheduleHistory'

// Role as text
const roleLabels: Record<Role, string> = {
    employee: 'Employee',
    accounting: 'Accounting',
    system_owner: 'System owner',
}

export default function EmployeeDetailPage() {
    // Id from the URL
    const { id } = useParams()
    const [employee, setEmployee] = useState<Employee | null>(null)
    const [periods, setPeriods] = useState<WorkSchedulePeriod[]>([])
    const [isLoading, setIsLoading] = useState(true)
    const [error, setError] = useState<string | null>(null)

    // Load the person, then their schedule
    useEffect(() => {
        if (!id) return
        let ignore = false

        loadEmployee(id)
            .then(async (person) => {
                if (!person) {
                    if (!ignore) setError('Employee not found.')
                    return
                }
                const list = await loadWorkSchedules(id)
                if (ignore) return
                setEmployee(person)
                setPeriods(list)
            })
            .catch(() => {
                if (!ignore) setError('Could not load the employee. Try again later.')
            })
            .finally(() => {
                if (!ignore) setIsLoading(false)
            })

        // Ignore a late answer
        return () => {
            ignore = true
        }
    }, [id])

    // Current and next period
    const current = periods.find((p) => p.isCurrent)
    const today = todayIso()
    const next = periods.filter((p) => p.validFrom > today).at(-1)

    return (
        <>
            <Link to="/employees" className={styles.back}>← Employees</Link>

            {isLoading ? (
                <p className={styles.empty}>Loading…</p>
            ) : error || !employee ? (
                <p className={styles.empty} role="alert">{error}</p>
            ) : (
                <>
                    {/* Name and key facts */}
                    <section className={styles.card}>
                        <h1 className={styles.title}>{employee.fullName}</h1>
                        <p className={styles.subtitle}>
                            {employee.email} · {roleLabels[employee.role]}
                        </p>
                        <dl className={styles.facts}>
                            <div className={styles.fact}>
                                <dt>Employed since</dt>
                                <dd>{formatDate(employee.employmentStart)}</dd>
                            </div>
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

                    {/* Schedule periods */}
                    <section className={styles.card}>
                        <h2 className={styles.sectionTitle}>Work schedule</h2>
                        <WorkScheduleHistory periods={periods} />
                    </section>
                </>
            )}
        </>
    )
}