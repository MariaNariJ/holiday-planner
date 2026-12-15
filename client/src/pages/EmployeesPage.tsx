import { useCallback, useEffect, useState } from 'react'
import AddEmployeePanel from '../components/AddEmployeePanel'
import { loadEmployees } from '../api/employees'
import type { Employee } from '../types'
import { formatDate, workTime } from '../utils/format'
import styles from '../styles/EmployeesPage.module.css'
import { getUserRole } from '../utils/auth'
import { Link } from 'react-router-dom'
import { api } from '../api/client'

export default function EmployeesPage() {
    const [employees, setEmployees] = useState<Employee[]>([])
    const [fullTimeWeeklyHours, setFullTimeWeeklyHours] = useState(37)
    const [isLoading, setIsLoading] = useState(true)
    const [error, setError] = useState<string | null>(null)
    const [isAdding, setIsAdding] = useState(false)
    // Short confirmation after an employee is added
    const [notice, setNotice] = useState<string | null>(null)
    // Accounting may only look; the system owner may add employees
    const canEdit = getUserRole() === 'system_owner'

    // Load the list once when the page opens
    useEffect(() => {
        let ignore = false

        Promise.all([
            loadEmployees(),
            api.api.holidayRulesGetAll(),
        ])
            .then(([list, response]) => {
                if (!ignore) {
                    setEmployees(list)

                    const rule = response.data.find(
                        r => r.key === 'full_time_weekly_hours' && r.isCurrent
                    )

                    setFullTimeWeeklyHours(rule?.value ?? 37)
                }
            })
            .catch(() => {
                if (!ignore) setError('Could not load employees. Try again later.')
            })
            .finally(() => {
                if (!ignore) setIsLoading(false)
            })

        // Ignore a late answer if the user has left the page
        return () => {
            ignore = true
        }
    }, [])

    // Same function every render, so the panel's Escape listener isn't added again and again
    const closePanel = useCallback(() => setIsAdding(false), [])

    function handleCreated(employee: Employee) {
        setEmployees((prev) => [...prev, employee])
        setIsAdding(false)
        setNotice(`${employee.fullName} was added.`)
    }

    // Alphabetical with Danish rules, so Æ, Ø and Å come last
    const sorted = [...employees].sort((a, b) => a.fullName.localeCompare(b.fullName, 'da'))

    return (
        <>
            <div className={styles.header}>
                <h1 className={styles.title}>Employees</h1>
                {canEdit && (
                    <button
                        type="button"
                        className={styles.addButton}
                        onClick={() => {
                            setNotice(null)
                            setIsAdding(true)
                        }}
                    >
                        + Add employee
                    </button>
                )}
            </div>

            {/* role="status" makes screen readers read the message without moving focus */}
            {notice && <p className={styles.notice} role="status">{notice}</p>}

            <section className={styles.section}>
                {isLoading ? (
                    <p className={styles.empty}>Loading…</p>
                ) : error ? (
                    <p className={styles.empty} role="alert">{error}</p>
                ) : sorted.length === 0 ? (
                    <p className={styles.empty}>No employees yet.</p>
                ) : (
                    <div className={styles.tableWrap}>
                        <table className={styles.table}>
                            <thead>
                            <tr>
                                <th scope="col">Name</th>
                                <th scope="col">Email</th>
                                <th scope="col">Role</th>
                                <th scope="col">Employed since</th>
                                <th scope="col">Work time</th>
                            </tr>
                            </thead>
                            <tbody>
                            {sorted.map((e) => (
                                <tr key={e.id}>
                                    <td className={styles.name}>
                                        {/* Open the employee's page */}
                                        <Link to={`/employees/${e.id}`}>{e.fullName}</Link>
                                    </td>
                                    <td>{e.email}</td>
                                    <td>{e.role === 'accounting' ? 'Accounting' : 'Employee'}</td>
                                    <td>{formatDate(e.employmentStart)}</td>
                                    <td>{workTime(e.weeklyHours, fullTimeWeeklyHours)}</td>
                                </tr>
                            ))}
                            </tbody>
                        </table>
                    </div>
                )}
            </section>

            {/* The panel is only shown while adding */}
            {isAdding && <AddEmployeePanel onClose={closePanel} onCreated={handleCreated} />}
        </>
    )
}