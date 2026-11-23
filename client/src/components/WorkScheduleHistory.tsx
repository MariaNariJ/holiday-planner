import type { WorkSchedulePeriod } from '../types'
import { weekdayLabels, weekdays, weeklyHours } from '../utils/employee'
import { formatDate } from '../utils/format'
import { todayIso } from '../utils/requests'
import { periodStatus, type PeriodStatus } from '../utils/workSchedule'
import styles from '../styles/WorkScheduleHistory.module.css'

const statusLabels: Record<PeriodStatus, string> = {
    current: 'Current',
    upcoming: 'Upcoming',
    past: 'Past',
}

// "1 Jan 2024 – 31 Dec 2026" or "From 1 Jan 2027"
function periodDates(period: WorkSchedulePeriod): string {
    return period.validTo
        ? `${formatDate(period.validFrom)} – ${formatDate(period.validTo)}`
        : `From ${formatDate(period.validFrom)}`
}

// Periods newest first; used on the employee page
export default function WorkScheduleHistory({ periods }: { periods: WorkSchedulePeriod[] }) {
    if (periods.length === 0) {
        return <p className={styles.empty}>No work schedule yet.</p>
    }

    const today = todayIso()

    return (
        <ul className={styles.list}>
            {periods.map((period) => {
                const status = periodStatus(period, today)
                return (
                    <li key={period.id} className={`${styles.period} ${styles[status]}`}>
                        <div className={styles.head}>
                            <span className={styles.dates}>{periodDates(period)}</span>
                            <span className={`${styles.badge} ${styles[`${status}Badge`]}`}>
                                {statusLabels[status]}
                            </span>
                            <span className={styles.hours}>
                                {Number(weeklyHours(period).toFixed(2))} h a week
                            </span>
                        </div>

                        {/* Mon to Fri */}
                        <dl className={styles.days}>
                            {weekdays.map((day) => {
                                const time = period[day]
                                return (
                                    <div key={day}>
                                        <dt>{weekdayLabels[day].slice(0, 3)}</dt>
                                        <dd>
                                            {time ? `${time.from}–${time.to}` : <span className={styles.off}>Off</span>}
                                        </dd>
                                    </div>
                                )
                            })}
                        </dl>
                    </li>
                )
            })}
        </ul>
    )
}