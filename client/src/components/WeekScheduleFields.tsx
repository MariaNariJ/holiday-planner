import { useId } from 'react'
import type { WeekSchedule, WorkDay } from '../types'
import { defaultSchedule, weekdayLabels, weekdays, weeklyHours } from '../utils/employee'
// Same look as the other panels
import styles from '../styles/NewRequestPanel.module.css'

type Props = {
    schedule: WeekSchedule
    onChange: (schedule: WeekSchedule) => void
}

// Mon–Fri times; used by Add employee and Add period
export default function WeekScheduleFields({ schedule, onChange }: Props) {
    // Unique id for the label
    const labelId = useId()

    // Change one day; null = day off
    function setDay(day: keyof WeekSchedule, value: WorkDay) {
        onChange({ ...schedule, [day]: value })
    }

    return (
        <>
            <div className={styles.field} role="group" aria-labelledby={labelId}>
                <span id={labelId}>Work schedule</span>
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
        </>
    )
}