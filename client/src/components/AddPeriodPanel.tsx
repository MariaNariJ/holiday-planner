import { useEffect, useState, type FormEvent } from 'react'
import { readServerErrors } from '../api/client'
import { addWorkSchedule } from '../api/employees'
import type { WeekSchedule, WorkSchedulePeriod } from '../types'
import { weekdayLabels, weekdays, weeklyHours } from '../utils/employee'
import { formatDate } from '../utils/format'
import { validatePeriod } from '../utils/workSchedule'
import WeekScheduleFields from './WeekScheduleFields'
import styles from '../styles/NewRequestPanel.module.css'

type Props = {
    userId: string
    startSchedule: WeekSchedule // latest period, so only changes are typed
    latestValidFrom: string | undefined
    onClose: () => void
    onAdded: (period: WorkSchedulePeriod) => void
}

export default function AddPeriodPanel({ userId, startSchedule, latestValidFrom, onClose, onAdded }: Props) {
    const [validFrom, setValidFrom] = useState('')
    const [schedule, setSchedule] = useState<WeekSchedule>(startSchedule)
    // Errors hidden until first try
    const [showErrors, setShowErrors] = useState(false)
    // Second step: check before saving
    const [isConfirming, setIsConfirming] = useState(false)
    const [isSending, setIsSending] = useState(false)
    const [serverErrors, setServerErrors] = useState<string[]>([])

    const errors = validatePeriod(validFrom, schedule, latestValidFrom)
    const isValid = Object.keys(errors).length === 0

    // Escape closes the panel
    useEffect(() => {
        function handleKey(event: KeyboardEvent) {
            if (event.key === 'Escape') onClose()
        }
        window.addEventListener('keydown', handleKey)
        return () => window.removeEventListener('keydown', handleKey)
    }, [onClose])

    // Step 1: check the form, then show the summary
    function handleContinue(event: FormEvent) {
        event.preventDefault()
        setShowErrors(true)
        if (isValid) setIsConfirming(true)
    }

    // Step 2: save
    async function handleSave() {
        if (isSending) return
        setIsSending(true)
        setServerErrors([])

        try {
            onAdded(await addWorkSchedule(userId, validFrom, schedule))
        } catch (error) {
            // For example 409: a newer period exists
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
                aria-labelledby="add-period-title"
                onClick={(e) => e.stopPropagation()}
                onSubmit={handleContinue}
                noValidate
            >
                <div className={styles.top}>
                    <h2 id="add-period-title">{isConfirming ? 'Check the new period' : 'Add work schedule period'}</h2>
                    <button type="button" className={styles.close} onClick={onClose} aria-label="Close">
                        ×
                    </button>
                </div>

                <div className={styles.body}>
                    {isConfirming ? (
                        <>
                            {/* Summary before saving */}
                            <p>
                                <strong>From {formatDate(validFrom)}</strong> · {Number(weeklyHours(schedule).toFixed(2))} hours a week
                            </p>
                            <ul>
                                {weekdays.map((day) => {
                                    const time = schedule[day]
                                    return (
                                        <li key={day}>
                                            {weekdayLabels[day]}: {time ? `${time.from}–${time.to}` : 'Day off'}
                                        </li>
                                    )
                                })}
                            </ul>
                            <p className={styles.blocked}>A period can't be changed or deleted after it's saved.</p>
                        </>
                    ) : (
                        <>
                            <label className={styles.field}>
                                Starts on
                                <input
                                    className={styles.input}
                                    type="date"
                                    value={validFrom}
                                    onChange={(e) => setValidFrom(e.target.value)}
                                    aria-invalid={showErrors && !!errors.validFrom}
                                    aria-describedby={showErrors && errors.validFrom ? 'validFrom-error' : undefined}
                                    autoFocus
                                />
                            </label>
                            {showErrors && errors.validFrom && (
                                <p id="validFrom-error" className={styles.blocked}>{errors.validFrom}</p>
                            )}

                            <WeekScheduleFields schedule={schedule} onChange={setSchedule} />
                            {showErrors && errors.schedule && <p className={styles.blocked}>{errors.schedule}</p>}
                        </>
                    )}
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
                        {isConfirming ? (
                            <>
                                <button type="button" className={styles.submit} onClick={handleSave} disabled={isSending}>
                                    {isSending ? 'Saving…' : 'Save period'}
                                </button>
                                <button type="button" className={styles.cancel} onClick={() => setIsConfirming(false)}>
                                    Go back
                                </button>
                            </>
                        ) : (
                            <>
                                <button type="submit" className={styles.submit}>Continue</button>
                                <button type="button" className={styles.cancel} onClick={onClose}>Cancel</button>
                            </>
                        )}
                    </div>
                </div>
            </form>
        </div>
    )
}