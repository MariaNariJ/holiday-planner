import { useEffect, useState, type FormEvent } from 'react'
import { Link } from 'react-router-dom'
import type {Account, Balance, HolidayRequest, WorkSchedulePeriod} from '../types'
import {calculateHolidayHours, checkRequest, getWeeklyHours, partDayHours, timeOptions, defaultRequestRules, type RequestRules} from '../utils/holiday'
import type { HolidayRuleDto } from '../api/api'
import { api, readServerErrors, toHolidayRequest } from '../api/client'
import { loadMyBalance } from '../api/balance'
import { loadTeamCalendar } from '../api/teamCalendar'
import { getUserId } from '../utils/auth'
import { formatDateRange } from '../utils/format'
import { colleaguesAway, type ColleagueAway } from '../utils/teamCalendar'
import styles from '../styles/NewRequestPanel.module.css'

type Props = {
    available: Record<Account, number>
    onClose: () => void
    onSubmit: (request: HolidayRequest) => void
}

type DisplayCheck = { state: 'ok' | 'bad' | 'todo'; text: string }

// Names shown before "and N more"
const MaxShown = 3

// Times to choose from
const Times = timeOptions()
function formatLocalDate(date: Date): string {
    const month = String(date.getMonth() + 1).padStart(2, '0')
    const day = String(date.getDate()).padStart(2, '0')

    return `${date.getFullYear()}-${month}-${day}`
}
export default function NewRequestPanel({ available, onClose, onSubmit }: Props) {
    const [account, setAccount] = useState<Account>('weeks_1_5')
    const [fromDate, setFromDate] = useState('')
    const [toDate, setToDate] = useState('')
    const [isPartDay, setIsPartDay] = useState(false)
    const [fromTime, setFromTime] = useState('')
    const [toTime, setToTime] = useState('')
    const [comment, setComment] = useState('')
    const [isSending, setIsSending] = useState(false)
    const [serverErrors, setServerErrors] = useState<string[]>([])
    const [holidays, setHolidays] = useState<string[] | null>(null)
    const [holidayRules, setHolidayRules] =
        useState<HolidayRuleDto[]>([])

    const [schedules, setSchedules] =
        useState<WorkSchedulePeriod[] | null>(null)
    const [today] = useState(() => new Date())
    // Saved with the dates they belong to
    const [away, setAway] = useState<{ key: string; list: ColleagueAway[] }>({ key: '', list: [] })
    const [firstDayBalance, setFirstDayBalance] = useState<{ date: string; balance: Balance } | null>(null)

    // A part day is a single day
    const lastDay = isPartDay ? fromDate : toDate

    useEffect(() => {
        let ignore = false

        api.api.holidayRulesGetAll()
            .then((res) => {
                if (!ignore) setHolidayRules(res.data)
            })
            .catch(() => {
                // The server still validates the request.
            })

        return () => {
            ignore = true
        }
    }, [])

    useEffect(() => {
        let ignore = false

        api.api.workSchedulesGetMine()
            .then((res) => {
                if (ignore) return

                setSchedules(res.data.map((s) => ({
                    id: s.id,
                    validFrom: s.validFrom,
                    validTo: s.validTo ?? null,
                    isCurrent: s.isCurrent,
                    monday: s.monday ?? null,
                    tuesday: s.tuesday ?? null,
                    wednesday: s.wednesday ?? null,
                    thursday: s.thursday ?? null,
                    friday: s.friday ?? null,
                })))
            })
            .catch(() => {
                // The server still calculates the actual hours.
            })

        return () => {
            ignore = true
        }
    }, [])
    // This year and the next two are enough
    useEffect(() => {
        let ignore = false
        const thisYear = new Date().getFullYear()

        Promise.all([0, 1, 2].map((i) => api.api.publicHolidaysGet({ year: thisYear + i })))
            .then((results) => {
                if (!ignore) setHolidays(results.flatMap((res) => res.data.map((h) => h.date ?? '')))
            })
            .catch(() => {
                // The server still calculates correctly
            })

        return () => {
            ignore = true
        }
    }, [])

    useEffect(() => {
        if (fromDate === '' || lastDay === '' || fromDate > lastDay) return
        let ignore = false
        const key = `${fromDate}|${lastDay}`

        loadTeamCalendar(fromDate, lastDay)
            .then((members) => {
                if (!ignore) setAway({ key, list: colleaguesAway(members, getUserId(), fromDate, lastDay) })
            })
            .catch(() => {
                // Only information
            })

        return () => {
            ignore = true
        }
    }, [fromDate, lastDay])

    // The server checks the balance on the first day
    useEffect(() => {
        if (fromDate === '') return
        let ignore = false

        loadMyBalance(fromDate)
            .then((balance) => {
                if (!ignore) setFirstDayBalance({ date: fromDate, balance })
            })
            .catch(() => {
                // Falls back to today's balance
            })

        return () => {
            ignore = true
        }
    }, [fromDate])

    const hasDates = fromDate !== '' && lastDay !== '' && (!isPartDay || (fromTime !== '' && toTime !== ''))
    const awayNow = away.key === `${fromDate}|${lastDay}` ? away.list : []

    // Whole days, or the hours between the times
    const wholeDays = calculateHolidayHours(fromDate, lastDay, holidays ?? [], schedules ?? [],)
    const days = wholeDays.days
    const hours = isPartDay ? (days > 0 ? partDayHours(fromTime, toTime) : 0) : wholeDays.hours

    const firstDay = firstDayBalance?.date === fromDate ? firstDayBalance.balance : null
    const availableOnFirstDay = firstDay
        ? (account === 'weeks_1_5' ? firstDay.weeks1To5.available : firstDay.week6.available)
        : available[account]
    const balanceAfter = availableOnFirstDay - hours
    const todayDate = formatLocalDate(today)

    const ruleValue = (key: string, date: string, fallback: number) =>
        holidayRules.find((r) =>
            r.key === key &&
            r.validFrom &&
            r.validFrom <= date &&
            (!r.validTo || date <= r.validTo)
        )?.value ?? fallback

    const requestRules: RequestRules = {
        mainHolidayDays: ruleValue('main_holiday_days', todayDate, defaultRequestRules.mainHolidayDays),
        noticeMonthsMainHoliday: ruleValue('notice_months_main_holiday', todayDate, defaultRequestRules.noticeMonthsMainHoliday),
        noticeMonthsOtherHoliday: ruleValue('notice_months_other_holiday', todayDate, defaultRequestRules.noticeMonthsOtherHoliday),
        mainHolidayStartMonth: ruleValue('main_holiday_start_month', todayDate, defaultRequestRules.mainHolidayStartMonth),
        mainHolidayEndMonth: ruleValue('main_holiday_end_month', todayDate, defaultRequestRules.mainHolidayEndMonth),
        maxDebtDays: ruleValue('max_debt_days', fromDate, 0),
        week6Deadline: firstDay?.week6.nextExpiry ?? null,
    }

    const weeklyHours = getWeeklyHours(fromDate, schedules ?? [])

    const isValid = hasDates
        && fromDate <= lastDay
        && fromDate >= formatLocalDate(today)
        && (!isPartDay || fromTime < toTime)

    const previewReady = hasDates
        && schedules !== null
        && holidayRules.length > 0
        && firstDay !== null
        && fromDate <= lastDay
        && holidays !== null

    const checks = previewReady
        ? checkRequest(
            account,
            fromDate,
            lastDay,
            days,
            hours,
            availableOnFirstDay,
            today,
            requestRules,
            weeklyHours,
        )
        : []

    if (hasDates && isPartDay && fromTime >= toTime) {
        checks.push({
            ok: false,
            text: 'To must be after From',
        })
    }

    const displayChecks: DisplayCheck[] = previewReady
        ? checks.map((c) => ({
            state: c.ok ? 'ok' : 'bad',
            text: c.text,
        }))
        : [
            {
                state: 'todo',
                text: 'Weekends and public holidays are not counted',
            },
            {
                state: 'todo',
                text: account === 'weeks_1_5'
                    ? `Notice (months): ${requestRules.noticeMonthsOtherHoliday}, or ${requestRules.noticeMonthsMainHoliday} for the main holiday`
                    : 'The 6th week is subject to its applicable deadline',
            },
            {
                state: 'todo',
                text: 'Your available holiday balance will be checked',
            },
        ]

    const icon = { ok: '✓', bad: '✕', todo: '–' }
    const iconClass = { ok: styles.iconOk, bad: styles.iconBad, todo: styles.iconTodo }

    useEffect(() => {
        function handleKey(event: KeyboardEvent) {
            if (event.key === 'Escape') onClose()
        }
        window.addEventListener('keydown', handleKey)
        return () => window.removeEventListener('keydown', handleKey)
    }, [onClose])

    async function handleSubmit(event: FormEvent) {
        event.preventDefault()
        if (!isValid || isSending) return

        setIsSending(true)
        setServerErrors([])

        try {
            const res = await api.api.holidayRequestsCreate({
                account,
                fromDate,
                toDate: lastDay,
                comment: comment.trim() || undefined,
                // The server reads "HH:mm:ss"
                fromTime: isPartDay ? `${fromTime}:00` : undefined,
                toTime: isPartDay ? `${toTime}:00` : undefined,
            })
            onSubmit(toHolidayRequest(res.data))
        } catch (error) {
            // The server has the final say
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
                aria-labelledby="new-request-title"
                onClick={(e) => e.stopPropagation()}
                onSubmit={handleSubmit}
            >
                <div className={styles.top}>
                    <h2 id="new-request-title">New holiday request</h2>
                    <button type="button" className={styles.close} onClick={onClose} aria-label="Close">
                        ×
                    </button>
                </div>

                <div className={styles.body}>
                    <label className={styles.field}>
                        Holiday type
                        <select
                            className={styles.input}
                            value={account}
                            onChange={(e) => setAccount(e.target.value as Account)}
                            autoFocus
                        >
                            <option value="weeks_1_5">Holiday · weeks 1–5 ({available.weeks_1_5.toFixed(2)} h left)</option>
                            <option value="week_6">6th holiday week ({available.week_6.toFixed(2)} h left)</option>
                        </select>
                    </label>

                    <label className={styles.checkbox}>
                        <input type="checkbox" checked={isPartDay} onChange={(e) => setIsPartDay(e.target.checked)} />
                        Part of a day
                    </label>

                    {isPartDay ? (
                        <>
                            <label className={styles.field}>
                                Day
                                <input
                                    className={styles.input}
                                    type="date"
                                    value={fromDate}
                                    onChange={(e) => setFromDate(e.target.value)}
                                />
                            </label>
                            <div className={styles.dates}>
                                <label className={styles.field}>
                                    From
                                    <select
                                        className={styles.input}
                                        value={fromTime}
                                        onChange={(e) => {
                                            const next = e.target.value
                                            setFromTime(next)
                                            // "To" must stay after "From"
                                            if (toTime && toTime <= next) setToTime('')
                                        }}
                                    >
                                        <option value="">Choose</option>
                                        {Times.map((t) => <option key={t} value={t}>{t}</option>)}
                                    </select>
                                </label>
                                <label className={styles.field}>
                                    To
                                    <select
                                        className={styles.input}
                                        value={toTime}
                                        onChange={(e) => setToTime(e.target.value)}
                                    >
                                        <option value="">Choose</option>
                                        {/* Only times after "From" */}
                                        {Times.filter((t) => !fromTime || t > fromTime).map((t) => (
                                            <option key={t} value={t}>{t}</option>
                                        ))}
                                    </select>
                                </label>
                            </div>
                            <p className={styles.hint}>The times must be inside your working hours that day.</p>
                        </>
                    ) : (
                        <>
                            <div className={styles.dates}>
                                <label className={styles.field}>
                                    First day
                                    <input
                                        className={styles.input}
                                        type="date"
                                        value={fromDate}
                                        onChange={(e) => setFromDate(e.target.value)}
                                    />
                                </label>
                                <label className={styles.field}>
                                    Last day
                                    <input
                                        className={styles.input}
                                        type="date"
                                        value={toDate}
                                        min={fromDate || undefined}
                                        onChange={(e) => setToDate(e.target.value)}
                                    />
                                </label>
                            </div>
                            <p className={styles.hint}>Weekends, public holidays and company days off are skipped.</p>
                        </>
                    )}

                    <div className={styles.summary} aria-live="polite">
                        <div className={styles.stat}>
                            <span className={styles.statLabel}>Working days</span>
                            <span className={styles.statValue}>{hasDates && schedules !== null && holidays !== null ? days : '–'}</span>
                        </div>
                        <div className={styles.stat}>
                            <span className={styles.statLabel}>Costs</span>
                            <span className={styles.statValue}>{hasDates && schedules !== null && holidays !== null ? `${hours.toFixed(2)} h` : '–'}</span>
                        </div>
                        <div className={styles.stat}>
                            <span className={styles.statLabel}>Left after</span>
                            <span className={`${styles.statValue} ${hasDates && balanceAfter < 0 ? styles.negative : ''}`}>
                                {previewReady ? `${balanceAfter.toFixed(2)} h` : '–'}
                            </span>
                        </div>
                    </div>

                    <ul className={styles.checks} aria-label="Rule check">
                        {displayChecks.map((c) => (
                            <li key={c.text} className={styles.check}>
                                <span className={iconClass[c.state]} aria-hidden="true">{icon[c.state]}</span>
                                <span className={c.state === 'todo' ? styles.todoText : undefined}>{c.text}</span>
                            </li>
                        ))}
                    </ul>

                    <div aria-live="polite">
                        {hasDates && awayNow.length > 0 && (
                            <div className={styles.alsoAway}>
                                <p className={styles.alsoAwayTitle}>
                                    {awayNow.length === 1 ? '1 colleague is also away' : `${awayNow.length} colleagues are also away`}
                                </p>
                                <ul>
                                    {awayNow.slice(0, MaxShown).map((c) => (
                                        <li key={`${c.name}-${c.fromDate}`}>
                                            {c.name} · {formatDateRange(c.fromDate, c.toDate)}
                                            {c.status === 'pending' && ' (pending)'}
                                        </li>
                                    ))}
                                </ul>
                                {awayNow.length > MaxShown && (
                                    <p className={styles.alsoAwayMore}>and {awayNow.length - MaxShown} more</p>
                                )}
                                <Link
                                    to={`/team-calendar?month=${fromDate.slice(0, 7)}`}
                                    className={styles.alsoAwayLink}
                                >
                                    {awayNow.length > MaxShown ? 'See all in team calendar' : 'See team calendar'}
                                </Link>
                            </div>
                        )}
                    </div>

                    <label className={`${styles.field} ${styles.commentField}`}>
                        Comment (optional)
                        <textarea
                            className={styles.input}
                            value={comment}
                            onChange={(e) => setComment(e.target.value)}
                        />
                    </label>
                </div>

                <div className={styles.bottomStack}>
                    {serverErrors.length > 0 && (
                        <div role="alert">
                            {serverErrors.map((message) => (
                                <p key={message} className={styles.blocked}>{message}</p>
                            ))}
                        </div>
                    )}
                    {hasDates && !isValid && (
                        <p className={styles.blocked}>Please choose valid future dates and times.</p>
                    )}
                    <div className={styles.bottom}>
                        <button type="submit" className={styles.submit} disabled={!isValid || isSending}>
                            {isSending ? 'Sending…' : 'Send request'}
                        </button>
                        <button type="button" className={styles.cancel} onClick={onClose}>Cancel</button>
                    </div>
                </div>
            </form>
        </div>
    )
}