import { useEffect, useState, type FormEvent } from 'react'
import { api, readServerErrors } from '../api/client'
import type { HolidayRuleDto } from '../api/api'
import { formatDate } from '../utils/format'
// Same table look as Employees, same form look as the side panels
import styles from '../styles/EmployeesPage.module.css'
import formStyles from '../styles/NewRequestPanel.module.css'

// Readable text and unit for each rule, in the order they are shown in the form
const ruleInfo: Record<string, { label: string; unit: string }> = {
    weeks_1_5_days_per_month: { label: 'Weeks 1–5: earned per month', unit: 'days' },
    week_6_hours_per_month: { label: '6th week: earned per month (full-time)', unit: 'hours' },
    full_time_weekly_hours: { label: 'Full-time weekly working hours', unit: 'hours' },
    main_holiday_days: { label: 'Main holiday length', unit: 'days' },
    notice_months_main_holiday: { label: 'Notice for main holiday', unit: 'months' },
    notice_months_other_holiday: { label: 'Notice for other holiday', unit: 'months' },
    max_debt_days: { label: 'Holiday debt allowed', unit: 'days' },
    max_transfer_days: { label: 'Transfer to next year: max days for weeks 1–5 (0 turns transfers off)', unit: 'days' },
    weeks_1_5_earning_start_month: { label: 'Weeks 1–5: earning start month', unit: 'months' },
    weeks_1_5_usage_months: { label: 'Weeks 1–5: usage period', unit: 'months' },
    week_6_earning_start_month: { label: '6th week: earning start month', unit: 'months' },
    week_6_usage_delay_months: { label: '6th week: delay after earning year', unit: 'months' },
    week_6_usage_months: { label: '6th week: usage period', unit: 'months' },
    main_holiday_start_month: { label: 'Main holiday: start month', unit: 'months' },
    main_holiday_end_month: { label: 'Main holiday: end month', unit: 'months' },
    weeks_1_5_transfer_deadline_month: { label: 'Weeks 1–5: transfer deadline month', unit: 'months' },
    week_6_transfer_deadline_month: { label: '6th week: transfer deadline month', unit: 'months' },
}
const ruleKeys = Object.keys(ruleInfo)

type Rule = {
    id: string
    key: string
    value: number
    validFrom: string
    validTo: string | null
    isCurrent: boolean
}

// Generated fields are optional, so missing ones get a safe default
function toRule(dto: HolidayRuleDto): Rule {
    return {
        id: dto.id ?? '',
        key: dto.key ?? '',
        value: dto.value ?? 0,
        validFrom: dto.validFrom ?? '',
        validTo: dto.validTo ?? null,
        isCurrent: dto.isCurrent ?? false,
    }
}

// Current = applies today. Upcoming = newest value, not started yet. Past = ended.
function status(rule: Rule): string {
    if (rule.isCurrent) return 'Current'
    return rule.validTo === null ? 'Upcoming' : 'Past'
}

// "1 month", "3 months", "2.08 days": no plural s when the value is exactly 1
function withUnit(value: number, unit: string, key?: string): string {
    const isCalendarMonth =
        key?.endsWith('_start_month') ||
        key?.endsWith('_end_month') ||
        key?.endsWith('_deadline_month')

    if (isCalendarMonth && Number.isInteger(value) && value >= 1 && value <= 12) {
        return new Date(2000, value - 1, 1)
            .toLocaleString('en-GB', { month: 'long' })
    }

    return `${value} ${value === 1 ? unit.slice(0, -1) : unit}`
}

// Tomorrow as "yyyy-mm-dd": a new value may never start today or earlier
function tomorrowIso(): string {
    const d = new Date()
    d.setDate(d.getDate() + 1)
    const month = String(d.getMonth() + 1).padStart(2, '0')
    const day = String(d.getDate()).padStart(2, '0')
    return `${d.getFullYear()}-${month}-${day}`
}

export default function RulesPage() {
    const [rules, setRules] = useState<Rule[]>([])
    const [isLoading, setIsLoading] = useState(true)
    const [isBusy, setIsBusy] = useState(false)
    const [error, setError] = useState<string | null>(null)
    const [notice, setNotice] = useState<string | null>(null)
    // Counting up makes the list load again after a change
    const [reloadKey, setReloadKey] = useState(0)
    // The "new value" form
    const [key, setKey] = useState(ruleKeys[0])
    const [value, setValue] = useState('')
    const [validFrom, setValidFrom] = useState('')
    const [preset, setPreset] = useState('business_esbjerg')
    const [presetValidFrom, setPresetValidFrom] = useState('')
    // A function, so the date is only read once when the page opens
    const [minDate] = useState(() => tomorrowIso())

    // Load all rule values (again after every change)
    useEffect(() => {
        let ignore = false

        api.api
            .holidayRulesGetAll()
            .then((res) => {
                if (!ignore) setRules(res.data.map(toRule))
            })
            .catch(() => {
                if (!ignore) setError('Could not load the rules. Try again later.')
            })
            .finally(() => {
                if (!ignore) setIsLoading(false)
            })

        return () => {
            ignore = true
        }
    }, [reloadKey])

    async function handleAdd(event: FormEvent) {
        event.preventDefault()
        setError(null)
        setNotice(null)

        const number = Number(value)
        if (value.trim() === '' || Number.isNaN(number) || number < 0 || validFrom === '') {
            setError('Choose a rule, enter a value of 0 or more and pick a start date.')
            return
        }

        // A value can't be changed afterwards, like a work schedule period
        const info = ruleInfo[key]
        if (!window.confirm(`${info.label}: ${withUnit(number, info.unit, key)} from ${formatDate(validFrom)}. This can't be changed afterwards. Continue?`)) return

        setIsBusy(true)
        try {
            await api.api.holidayRulesAdd({ key, value: number, validFrom })
            setNotice(`${info.label} will be ${withUnit(number, info.unit, key)} from ${formatDate(validFrom)}.`)
            setValue('')
            setValidFrom('')
            setReloadKey((k) => k + 1)
        } catch (e) {
            setError(readServerErrors(e).join(' '))
        } finally {
            setIsBusy(false)
        }
    }

    async function handleApplyPreset(event: FormEvent) {
        event.preventDefault()
        setError(null)
        setNotice(null)

        if (!presetValidFrom || presetValidFrom < minDate) {
            setError('Choose a future start date.')
            return
        }

        const name = preset === 'business_esbjerg'
            ? 'Business Esbjerg'
            : 'Ferieloven (minimum)'

        if (!window.confirm(
            `Apply ${name} from ${formatDate(presetValidFrom)}? All holiday rule values will be set to the preset defaults from this date. Continue?`
        )) return

        setIsBusy(true)

        try {
            await api.api.holidayRulesApplyPreset({
                preset,
                validFrom: presetValidFrom,
            })

            setNotice(`${name} will apply from ${formatDate(presetValidFrom)}.`)
            setPresetValidFrom('')
            setReloadKey((k) => k + 1)
        } catch (e) {
            setError(readServerErrors(e).join(' '))
        } finally {
            setIsBusy(false)
        }
    }
    return (
        <>
            <div className={styles.header}>
                <h1 className={styles.title}>Holiday rules</h1>
            </div>

            <p className={formStyles.hint}>
                A new value applies from its start date. Old values are kept, so holiday that has already been earned is never recalculated.
            </p>

            {notice && <p className={styles.notice} role="status">{notice}</p>}
            {error && <p className={formStyles.blocked} role="alert">{error}</p>}
            <h2>Rule presets</h2>

            <p className={formStyles.hint}>
                Apply a predefined set of holiday rules from a future date.
                Individual rules can be adjusted afterwards.
            </p>

            <form className={styles.addForm} onSubmit={handleApplyPreset}>
                <label className={formStyles.field}>
                    Preset
                    <select
                        className={formStyles.input}
                        value={preset}
                        onChange={(e) => setPreset(e.target.value)}
                    >
                        <option value="business_esbjerg">
                            Business Esbjerg
                        </option>
                        <option value="ferieloven_minimum">
                            Ferieloven (minimum)
                        </option>
                    </select>
                </label>

                <label className={formStyles.field}>
                    Valid from
                    <input
                        className={formStyles.input}
                        type="date"
                        min={minDate}
                        value={presetValidFrom}
                        onChange={(e) => setPresetValidFrom(e.target.value)}
                        required
                    />
                </label>

                <button
                    type="submit"
                    className={styles.addButton}
                    disabled={isBusy}
                >
                    Apply preset
                </button>
            </form>

            <h2>Individual rules</h2>
            {/* Add a new value of a rule */}
            <form className={styles.addForm} onSubmit={handleAdd}>
                <label className={formStyles.field}>
                    Rule
                    <select className={formStyles.input} value={key} onChange={(e) => setKey(e.target.value)}>
                        {ruleKeys.map((k) => (
                            <option key={k} value={k}>{ruleInfo[k].label}</option>
                        ))}
                    </select>
                </label>
                <label className={formStyles.field}>
                    New value ({ruleInfo[key].unit})
                    <input
                        className={formStyles.input}
                        type="number"
                        min={0}
                        step={0.001}
                        value={value}
                        onChange={(e) => setValue(e.target.value)}
                    />
                </label>
                <label className={formStyles.field}>
                    Valid from
                    <input
                        className={formStyles.input}
                        type="date"
                        min={minDate}
                        value={validFrom}
                        onChange={(e) => setValidFrom(e.target.value)}
                    />
                </label>
                <button type="submit" className={styles.addButton} disabled={isBusy}>Add new value</button>
            </form>

            <section className={styles.section}>
                {isLoading ? (
                    <p className={styles.empty}>Loading…</p>
                ) : rules.length === 0 ? (
                    <p className={styles.empty}>No rules found.</p>
                ) : (
                    <div className={styles.tableWrap}>
                        <table className={styles.table}>
                            <thead>
                            <tr>
                                <th scope="col">Rule</th>
                                <th scope="col">Value</th>
                                <th scope="col">Valid from</th>
                                <th scope="col">Valid to</th>
                                <th scope="col">Status</th>
                            </tr>
                            </thead>
                            <tbody>
                            {rules.map((r) => (
                                <tr key={r.id}>
                                    <td className={styles.name}>{ruleInfo[r.key]?.label ?? r.key}</td>
                                    <td>{ruleInfo[r.key] ? withUnit(r.value, ruleInfo[r.key].unit, r.key) : r.value}</td>
                                    <td>{formatDate(r.validFrom)}</td>
                                    <td>{r.validTo ? formatDate(r.validTo) : '–'}</td>
                                    <td>{status(r)}</td>
                                </tr>
                            ))}
                            </tbody>
                        </table>
                    </div>
                )}
            </section>
        </>
    )
}