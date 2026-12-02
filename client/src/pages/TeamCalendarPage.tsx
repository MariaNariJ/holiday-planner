import { useEffect, useState } from 'react'
import { loadDaysOff, loadTeamCalendar } from '../api/teamCalendar'
import type { DayOff, TeamMember } from '../types'
import { getUserId } from '../utils/auth'
import { todayIso } from '../utils/requests'
import { absenceOn, awayCount, daysInMonth, isWeekend, meFirst, monthRange } from '../utils/teamCalendar'
// Same title and cards as the other pages
import pageStyles from '../styles/EmployeeDetailPage.module.css'
import styles from '../styles/TeamCalendarPage.module.css'

// Weekday letter, e.g. "M"
function weekdayLetter(date: string): string {
    return new Date(`${date}T00:00:00Z`).toLocaleDateString('en-GB', { weekday: 'narrow', timeZone: 'UTC' })
}

export default function TeamCalendarPage() {
    const now = new Date()
    const [year, setYear] = useState(now.getFullYear())
    const [month, setMonth] = useState(now.getMonth() + 1)
    const [members, setMembers] = useState<TeamMember[]>([])
    const [daysOff, setDaysOff] = useState<DayOff[]>([])
    const [isLoading, setIsLoading] = useState(true)
    const [error, setError] = useState<string | null>(null)

    // Load the month when it changes
    useEffect(() => {
        let ignore = false
        const { from, to } = monthRange(year, month)

        Promise.all([
            loadTeamCalendar(from, to),
            // Calendar still works without days off
            loadDaysOff(year).catch(() => []),
        ])
            .then(([list, off]) => {
                if (ignore) return
                setMembers(list)
                setDaysOff(off)
            })
            .catch(() => {
                if (!ignore) setError('Could not load the team calendar. Try again later.')
            })
            .finally(() => {
                if (!ignore) setIsLoading(false)
            })

        // Ignore a late answer
        return () => {
            ignore = true
        }
    }, [year, month])

    // Go one month back or forward
    function changeMonth(step: number) {
        const date = new Date(year, month - 1 + step, 1)
        setYear(date.getFullYear())
        setMonth(date.getMonth() + 1)
        setIsLoading(true)
        setError(null)
    }

    const days = daysInMonth(year, month)
    const myId = getUserId()
    const rows = meFirst(members, myId ?? '')
    const today = todayIso()
    const monthLabel = new Date(year, month - 1, 1).toLocaleDateString('en-GB', { month: 'long', year: 'numeric' })
    const dayOffNames = new Map(daysOff.map((d) => [d.date, d.name]))

    // Nobody works on this day
    function isClosed(date: string): boolean {
        return isWeekend(date) || dayOffNames.has(date)
    }

    // Colour for weekend or day off
    function closedClass(date: string): string {
        if (dayOffNames.has(date)) return styles.dayOff
        if (isWeekend(date)) return styles.weekend
        return ''
    }

    return (
        <>
            <h1 className={pageStyles.title}>Team calendar</h1>
            <p className={pageStyles.lead}>Who is away. Only dates are shown, never comments.</p>

            {/* Month switcher and legend */}
            <div className={styles.toolbar}>
                <button type="button" onClick={() => changeMonth(-1)} aria-label="Previous month">‹</button>
                <span className={styles.monthLabel} aria-live="polite">{monthLabel}</span>
                <button type="button" onClick={() => changeMonth(1)} aria-label="Next month">›</button>

                {/* What the colours mean */}
                <ul className={styles.legend}>
                    <li><span className={`${styles.swatch} ${styles.approved}`} /> Approved</li>
                    <li><span className={`${styles.swatch} ${styles.pending}`} /> Pending</li>
                    <li><span className={`${styles.swatch} ${styles.weekend}`} /> Weekend</li>
                    <li><span className={`${styles.swatch} ${styles.dayOff}`} /> Public holiday / day off</li>
                </ul>
            </div>

            {isLoading ? (
                <p className={pageStyles.empty}>Loading…</p>
            ) : error ? (
                <p className={pageStyles.empty} role="alert">{error}</p>
            ) : rows.length === 0 ? (
                <p className={pageStyles.empty}>No employees yet.</p>
            ) : (
                <section className={pageStyles.card}>
                    {/* Scrolls sideways on small screens */}
                    <div className={styles.scroll}>
                        <table className={styles.grid}>
                            <caption className={styles.srOnly}>Who is away in {monthLabel}</caption>
                            <thead>
                            <tr>
                                <th scope="col" className={styles.nameCell}>Employee</th>
                                {days.map((date) => (
                                    <th
                                        key={date}
                                        scope="col"
                                        title={dayOffNames.get(date)}
                                        className={`${styles.dayHead} ${closedClass(date)} ${date === today ? styles.today : ''}`}
                                    >
                                        {weekdayLetter(date)}
                                        <br />
                                        {Number(date.slice(8))}
                                        {/* Day off name for screen readers */}
                                        {dayOffNames.has(date) && <span className={styles.srOnly}>{dayOffNames.get(date)}</span>}
                                    </th>
                                ))}
                            </tr>
                            </thead>

                            <tbody>
                            {rows.map((member) => (
                                <tr key={member.id} className={member.id === myId ? styles.meRow : undefined}>
                                    <th scope="row" className={styles.nameCell}>
                                        {member.fullName}
                                        {member.id === myId && ' (you)'}
                                    </th>
                                    {days.map((date) => {
                                        const absence = isClosed(date) ? undefined : absenceOn(member, date)
                                        return (
                                            <td
                                                key={date}
                                                title={dayOffNames.get(date)}
                                                className={absence ? styles[absence.status] : closedClass(date) || undefined}
                                            >
                                                {/* Text for screen readers */}
                                                {absence && (
                                                    <span className={styles.srOnly}>
                              {absence.status === 'approved' ? 'Away' : 'Pending'}
                            </span>
                                                )}
                                            </td>
                                        )
                                    })}
                                </tr>
                            ))}
                            </tbody>

                            {/* How many are away each day */}
                            <tfoot>
                            <tr className={styles.awayRow}>
                                <th scope="row" className={styles.nameCell}>Away</th>
                                {days.map((date) => {
                                    const count = isClosed(date) ? 0 : awayCount(rows, date)
                                    return (
                                        <td key={date} title={dayOffNames.get(date)} className={closedClass(date) || undefined}>
                                            {count > 0 ? count : ''}
                                        </td>
                                    )
                                })}
                            </tr>
                            </tfoot>
                        </table>
                    </div>
                </section>
            )}
        </>
    )
}