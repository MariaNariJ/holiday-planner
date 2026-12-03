import { useEffect, useState } from 'react'
import { useSearchParams } from 'react-router-dom'
import { loadDaysOff, loadTeamCalendar } from '../api/teamCalendar'
import type { DayOff, TeamMember } from '../types'
import { getUserId } from '../utils/auth'
import { todayIso } from '../utils/requests'
import { absenceOn, awayCount, daysInMonth, isWeekend, meFirst, monthRange, parseMonth, weekGroups } from '../utils/teamCalendar'
import pageStyles from '../styles/EmployeeDetailPage.module.css'
import styles from '../styles/TeamCalendarPage.module.css'

function weekdayLetter(date: string): string {
    return new Date(`${date}T00:00:00Z`).toLocaleDateString('en-GB', { weekday: 'narrow', timeZone: 'UTC' })
}

export default function TeamCalendarPage() {
    // ?month=2027-01 from the request form
    const [searchParams] = useSearchParams()
    const start = parseMonth(searchParams.get('month'))
    const [year, setYear] = useState(start.year)
    const [month, setMonth] = useState(start.month)
    const [members, setMembers] = useState<TeamMember[]>([])
    const [daysOff, setDaysOff] = useState<DayOff[]>([])
    const [isLoading, setIsLoading] = useState(true)
    const [error, setError] = useState<string | null>(null)

    useEffect(() => {
        let ignore = false
        const { from, to } = monthRange(year, month)

        Promise.all([
            loadTeamCalendar(from, to),
            // Works without days off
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

    // Weekend or day off
    function isClosed(date: string): boolean {
        return isWeekend(date) || dayOffNames.has(date)
    }

    function closedClass(date: string): string {
        if (dayOffNames.has(date)) return styles.dayOff
        if (isWeekend(date)) return styles.weekend
        return ''
    }

    return (
        <>
            <h1 className={pageStyles.title}>Team calendar</h1>
            <p className={pageStyles.lead}>Who is away. Only dates are shown, never comments.</p>

            <div className={styles.toolbar}>
                <button type="button" onClick={() => changeMonth(-1)} aria-label="Previous month">‹</button>
                <span className={styles.monthLabel} aria-live="polite">{monthLabel}</span>
                <button type="button" onClick={() => changeMonth(1)} aria-label="Next month">›</button>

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
                    <div className={styles.scroll}>
                        <table className={styles.grid}>
                            <caption className={styles.srOnly}>Who is away in {monthLabel}</caption>
                            <thead>
                            <tr>
                                <td className={styles.nameCell} />
                                {weekGroups(days).map((g) => (
                                    <th key={g.week} colSpan={g.length} scope="colgroup" className={styles.weekHead}>
                                        {g.length >= 3 ? `Week ${g.week}` : g.week}
                                    </th>
                                ))}
                            </tr>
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
                                                {/* For screen readers */}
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

                            <tfoot>
                            <tr className={styles.awayRow}>
                                <th scope="row" className={styles.nameCell}>Away total</th>
                                {days.map((date) => {
                                    const count = isClosed(date) ? 0 : awayCount(rows, date)
                                    return (
                                        <td key={date} title={dayOffNames.get(date)} className={closedClass(date) || undefined}>
                                            {count > 0 && <span className={styles.count}>{count}</span>}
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