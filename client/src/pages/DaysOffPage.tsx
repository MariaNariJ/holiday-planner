import { useEffect, useState, type FormEvent } from 'react'
import { api, readServerErrors } from '../api/client'
import type { PublicHolidayDto } from '../api/api'
import { formatDate } from '../utils/format'
// Same table look as Employees, same form look as the side panels
import styles from '../styles/EmployeesPage.module.css'
import formStyles from '../styles/NewRequestPanel.module.css'

type DayOff = { id: string; date: string; name: string; kind: 'public' | 'company' }

// Generated fields are optional, so missing ones become empty text
function toDayOff(dto: PublicHolidayDto): DayOff {
    return {
        id: dto.id ?? '',
        date: dto.date ?? '',
        name: dto.name ?? '',
        kind: dto.kind === 'company' ? 'company' : 'public',
    }
}

const kindLabel = { public: 'Public holiday', company: 'Company day off' }

export default function DaysOffPage() {
    // A function, so the date is only read once when the page opens
    const [year, setYear] = useState(() => new Date().getFullYear())
    const [days, setDays] = useState<DayOff[]>([])
    const [isLoading, setIsLoading] = useState(true)
    const [isBusy, setIsBusy] = useState(false)
    const [error, setError] = useState<string | null>(null)
    const [notice, setNotice] = useState<string | null>(null)
    // Counting up makes the list load again after a change
    const [reloadKey, setReloadKey] = useState(0)
    // The "add company day off" form
    const [newDate, setNewDate] = useState('')
    const [newName, setNewName] = useState('')

    // Load the days off for the chosen year (again after every change)
    useEffect(() => {
        let ignore = false

        api.api
            .publicHolidaysGet({ year })
            .then((res) => {
                if (!ignore) setDays(res.data.map(toDayOff))
            })
            .catch(() => {
                if (!ignore) setError('Could not load the days off. Try again later.')
            })
            .finally(() => {
                if (!ignore) setIsLoading(false)
            })

        // Ignore a late answer for a year we have already left
        return () => {
            ignore = true
        }
    }, [year, reloadKey])

    function changeYear(next: number) {
        setIsLoading(true)
        setYear(next)
    }

    // Runs one change (import, add or remove), shows the result and reloads the list
    async function run(action: () => Promise<unknown>, success: string) {
        setIsBusy(true)
        setError(null)
        setNotice(null)
        try {
            await action()
            setNotice(success)
            setReloadKey((k) => k + 1)
        } catch (e) {
            setError(readServerErrors(e).join(' '))
        } finally {
            setIsBusy(false)
        }
    }

    function handleAdd(event: FormEvent) {
        event.preventDefault()
        if (newDate === '' || newName.trim() === '') {
            setError('Choose a date and enter a name.')
            return
        }
        void run(async () => {
            await api.api.publicHolidaysAddCompanyDay({ date: newDate, name: newName.trim() })
            setNewDate('')
            setNewName('')
            // Show the year the new day belongs to
            changeYear(Number(newDate.slice(0, 4)))
        }, `${newName.trim()} was added.`)
    }

    function handleRemove(day: DayOff) {
        if (!window.confirm(`Remove ${day.name} (${formatDate(day.date)})?`)) return
        void run(() => api.api.publicHolidaysDeleteCompanyDay(day.id), `${day.name} was removed.`)
    }

    return (
        <>
            <div className={styles.header}>
                <h1 className={styles.title}>Days off</h1>
                <button
                    type="button"
                    className={styles.addButton}
                    disabled={isBusy}
                    onClick={() => void run(() => api.api.publicHolidaysImport({ year }),
                        `Danish public holidays for ${year} are imported.`)}
                >
                    Import public holidays {year}
                </button>
            </div>

            {/* Year picker */}
            <div className={formStyles.dates}>
                <button type="button" className={formStyles.cancel} onClick={() => changeYear(year - 1)} aria-label="Previous year">‹</button>
                <h2>{year}</h2>
                <button type="button" className={formStyles.cancel} onClick={() => changeYear(year + 1)} aria-label="Next year">›</button>
            </div>

            {notice && <p className={styles.notice} role="status">{notice}</p>}
            {error && <p className={formStyles.blocked} role="alert">{error}</p>}

            {/* Add a company day off */}
            <form className={styles.addForm} onSubmit={handleAdd}>
                <label className={formStyles.field}>
                    Date
                    <input className={formStyles.input} type="date" value={newDate} onChange={(e) => setNewDate(e.target.value)} />
                </label>
                <label className={formStyles.field}>
                    Name
                    <input
                        className={formStyles.input}
                        value={newName}
                        maxLength={100}
                        placeholder="e.g. Christmas Eve"
                        onChange={(e) => setNewName(e.target.value)}
                    />
                </label>
                <button type="submit" className={styles.addButton} disabled={isBusy}>Add company day off</button>
            </form>

            <section className={styles.section}>
                {isLoading ? (
                    <p className={styles.empty}>Loading…</p>
                ) : days.length === 0 ? (
                    <p className={styles.empty}>No days off for {year} yet. Import the public holidays to start.</p>
                ) : (
                    <div className={styles.tableWrap}>
                        <table className={styles.table}>
                            <thead>
                            <tr>
                                <th scope="col">Date</th>
                                <th scope="col">Name</th>
                                <th scope="col">Type</th>
                                <th scope="col"><span className={formStyles.hint}>Actions</span></th>
                            </tr>
                            </thead>
                            <tbody>
                            {days.map((d) => (
                                <tr key={d.id}>
                                    <td className={styles.name}>{formatDate(d.date)}</td>
                                    <td>{d.name}</td>
                                    <td>{kindLabel[d.kind]}</td>
                                    <td>
                                        {/* Public holidays are set by law and can't be removed */}
                                        {d.kind === 'company' && (
                                            <button type="button" className={formStyles.cancel} disabled={isBusy} onClick={() => handleRemove(d)}>
                                                Remove
                                            </button>
                                        )}
                                    </td>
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