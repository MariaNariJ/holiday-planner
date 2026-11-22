import { useEffect, useState, type FormEvent } from 'react'
import { readServerErrors } from '../api/client'
import { createEmployee } from '../api/employees'
import type { Employee, NewEmployee, Role, WeekSchedule, WorkDay } from '../types'
import { defaultSchedule, minPasswordLength, validateEmployee, weekdayLabels, weekdays, weeklyHours } from '../utils/employee'
// Same look as the holiday request panel
import styles from '../styles/NewRequestPanel.module.css'

type Props = {
    onClose: () => void
    onCreated: (employee: Employee) => void
}

export default function AddEmployeePanel({ onClose, onCreated }: Props) {
    const [fullName, setFullName] = useState('')
    const [email, setEmail] = useState('')
    const [role, setRole] = useState<Role>('employee')
    const [employmentStart, setEmploymentStart] = useState('')
    // We start with the normal 37-hour week, so most new employees need no changes
    const [schedule, setSchedule] = useState<WeekSchedule>(defaultSchedule)
    const [temporaryPassword, setTemporaryPassword] = useState('')
    // Errors are hidden until the first submit, so the form isn't red from the start
    const [showErrors, setShowErrors] = useState(false)
    const [isSending, setIsSending] = useState(false)
    const [serverErrors, setServerErrors] = useState<string[]>([])
    
    const input: NewEmployee = {
        fullName,
        email,
        role,
        employmentStart,
        schedule,
        temporaryPassword,
    }
    const errors = validateEmployee(input)
    const isValid = Object.keys(errors).length === 0

    // Close the panel when the user presses Escape
    useEffect(() => {
        function handleKey(event: KeyboardEvent) {
            if (event.key === 'Escape') onClose()
        }
        window.addEventListener('keydown', handleKey)
        return () => window.removeEventListener('keydown', handleKey)
    }, [onClose])

    // Links an input to its error text, so screen readers read the error too
    function errorId(field: keyof NewEmployee) {
        return showErrors && errors[field] ? `${field}-error` : undefined
    }

    function fieldError(field: keyof NewEmployee) {
        const id = errorId(field)
        return id ? <p id={id} className={styles.blocked}>{errors[field]}</p> : null
    }

    // Changes one day of the schedule; null means a day off
    function setDay(day: keyof WeekSchedule, value: WorkDay) {
        setSchedule((prev) => ({ ...prev, [day]: value }))
    }
    
    async function handleSubmit(event: FormEvent) {
        event.preventDefault()
        setShowErrors(true)
        if (!isValid || isSending) return

        setIsSending(true)
        setServerErrors([])

        try {
            onCreated(await createEmployee(input))
        } catch (error) {
            // For example: the email is already used
            setServerErrors(readServerErrors(error))
        } finally {
            setIsSending(false)
        }
    }

    return (
        <div className={styles.overlay} onClick={onClose}>
            <form
                className={styles.panel}
                role="dialog"
                aria-modal="true"
                aria-labelledby="add-employee-title"
                onClick={(e) => e.stopPropagation()}
                onSubmit={handleSubmit}
                noValidate
            >
                <div className={styles.top}>
                    <h2 id="add-employee-title">Add employee</h2>
                    <button type="button" className={styles.close} onClick={onClose} aria-label="Close">
                        ×
                    </button>
                </div>

                <div className={styles.body}>
                    <label className={styles.field}>
                        Full name
                        <input
                            className={styles.input}
                            value={fullName}
                            onChange={(e) => setFullName(e.target.value)}
                            aria-invalid={!!errorId('fullName')}
                            aria-describedby={errorId('fullName')}
                            autoFocus
                        />
                    </label>
                    {fieldError('fullName')}

                    <label className={styles.field}>
                        Email
                        <input
                            className={styles.input}
                            type="email"
                            value={email}
                            onChange={(e) => setEmail(e.target.value)}
                            aria-invalid={!!errorId('email')}
                            aria-describedby={errorId('email')}
                        />
                    </label>
                    {fieldError('email')}

                    <div className={styles.dates}>
                        <label className={styles.field}>
                            Role
                            <select className={styles.input} value={role} onChange={(e) => setRole(e.target.value as Role)}>
                                <option value="employee">Employee</option>
                                <option value="accounting">Accounting</option>
                            </select>
                        </label>
                        <label className={styles.field}>
                            Employed from
                            <input
                                className={styles.input}
                                type="date"
                                value={employmentStart}
                                onChange={(e) => setEmploymentStart(e.target.value)}
                                aria-invalid={!!errorId('employmentStart')}
                                aria-describedby={errorId('employmentStart')}
                            />
                        </label>
                    </div>
                    {fieldError('employmentStart')}

                    <div className={styles.field} role="group" aria-labelledby="schedule-label">
                        <span id="schedule-label">Work schedule</span>
                        {weekdays.map((day) => {
                            const times = schedule[day]
                            const label = weekdayLabels[day]
                            return (
                                <div key={day} className={styles.dayRow}>
                                    <label>
                                        <input
                                            type="checkbox"
                                            checked={times !== null}
                                            onChange={(e) => setDay(day, e.target.checked ? defaultSchedule[day] : null)}
                                        />{' '}
                                        {label}
                                    </label>
                                    {times ? (
                                        <>
                                            <input
                                                className={styles.input}
                                                type="time"
                                                aria-label={`${label} from`}
                                                value={times.from}
                                                onChange={(e) => setDay(day, { ...times, from: e.target.value })}
                                            />
                                            <input
                                                className={styles.input}
                                                type="time"
                                                aria-label={`${label} to`}
                                                value={times.to}
                                                onChange={(e) => setDay(day, { ...times, to: e.target.value })}
                                            />
                                        </>
                                    ) : (
                                        <span className={`${styles.hint} ${styles.dayOff}`}>Day off</span>
                                    )}
                                </div>
                            )
                        })}
                    </div>
                    <p className={styles.hint}>{weeklyHours(schedule).toFixed(2)} hours a week</p>
                    {fieldError('schedule')}

                    <label className={styles.field}>
                        Temporary password
                        <input
                            className={styles.input}
                            type="text"
                            autoComplete="off"
                            value={temporaryPassword}
                            onChange={(e) => setTemporaryPassword(e.target.value)}
                            aria-invalid={!!errorId('temporaryPassword')}
                            aria-describedby={`password-hint ${errorId('temporaryPassword') ?? ''}`.trim()}
                        />
                    </label>
                    <p id="password-hint" className={styles.hint}>
                        At least {minPasswordLength} characters. Give it to the employee in person.
                    </p>
                    {fieldError('temporaryPassword')}
                </div>

                <div className={styles.bottomStack}>
                    {serverErrors.length > 0 && (
                        <div role="alert">
                            {serverErrors.map((message) => (
                                <p key={message} className={styles.blocked}>{message}</p>
                            ))}
                        </div>
                    )}
                    <div className={styles.bottom}>
                        <button type="submit" className={styles.submit} disabled={isSending}>
                            {isSending ? 'Saving…' : 'Add employee'}
                        </button>
                        <button type="button" className={styles.cancel} onClick={onClose}>Cancel</button>
                    </div>
                </div>
            </form>
        </div>
    )
}