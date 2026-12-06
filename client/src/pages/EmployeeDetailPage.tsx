import { useCallback, useEffect, useState } from 'react'
import { Link, useParams } from 'react-router-dom'
import { loadEmployee, loadWorkSchedules } from '../api/employees'
import type { Employee, Role, WeekSchedule, WorkSchedulePeriod } from '../types'
import { formatDate } from '../utils/format'
import { defaultSchedule, weeklyHours } from '../utils/employee'
import { todayIso } from '../utils/requests'
import { getUserRole } from '../utils/auth'
import WorkScheduleHistory from '../components/WorkScheduleHistory'
import AddPeriodPanel from '../components/AddPeriodPanel'
import styles from '../styles/EmployeeDetailPage.module.css'
import LedgerTable from '../components/LedgerTable'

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
    const [isAdding, setIsAdding] = useState(false)
    const [notice, setNotice] = useState<string | null>(null)
    // Accounting and system owner may add periods (stakeholder clarification)
    const role = getUserRole()
    const canEdit = role === 'system_owner' || role === 'accounting'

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

    // Newest period comes first
    const latest = periods[0]

    // New period starts with the latest times; only the days, not id or dates
    const startSchedule: WeekSchedule = latest
        ? {
            monday: latest.monday,
            tuesday: latest.tuesday,
            wednesday: latest.wednesday,
            thursday: latest.thursday,
            friday: latest.friday,
        }
        : defaultSchedule

    // Same function every render, so the panel's Escape listener isn't added again
    const closePanel = useCallback(() => setIsAdding(false), [])

    // Reload, because the old period now gets an end date
    async function handleAdded(period: WorkSchedulePeriod) {
        setIsAdding(false)
        setNotice(`New period from ${formatDate(period.validFrom)} was added.`)
        if (!id) return
        try {
            setPeriods(await loadWorkSchedules(id))
        } catch {
            setError('Could not reload the schedule. Try again later.')
        }
    }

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
                        <div className={styles.sectionHeader}>
                            <h2 className={styles.sectionTitle}>Work schedule</h2>
                            {canEdit && (
                                <button
                                    type="button"
                                    className={styles.addButton}
                                    onClick={() => {
                                        setNotice(null)
                                        setIsAdding(true)
                                    }}
                                >
                                    + Add period
                                </button>
                            )}
                        </div>
                        {notice && <p className={styles.notice} role="status">{notice}</p>}
                        <WorkScheduleHistory periods={periods} />
                    </section>

                    {/* Earned, used and left month by month */}
                    <section className={styles.card}>
                        <h2 className={styles.sectionTitle}>Holiday ledger</h2>
                        {id && <LedgerTable userId={id} />}
                    </section>
                    
                    {/* Only shown while adding */}
                    {isAdding && id && (
                        <AddPeriodPanel
                            userId={id}
                            startSchedule={startSchedule}
                            latestValidFrom={latest?.validFrom}
                            onClose={closePanel}
                            onAdded={handleAdded}
                        />
                    )}
                </>
            )}
        </>
    )
}