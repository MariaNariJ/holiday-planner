import type { Account } from '../types'

// Business Esbjerg work schedule: hours per weekday (0 = Sunday, 6 = Saturday)
const hoursPerWeekday = [0, 7.5, 7.5, 7.5, 7.5, 7, 0]

// Max debt for weeks 1–5: 1 week
const MaxDebtHours = 37


// "2026-12-29" from a Date, using local time
function toIsoDate(date: Date): string {
    const month = String(date.getMonth() + 1).padStart(2, '0')
    const day = String(date.getDate()).padStart(2, '0')
    return `${date.getFullYear()}-${month}-${day}`
}

// holidays = dates like "2026-12-24" (public holidays and company days off from the API)
export function calculateHolidayHours(fromDate: string, toDate: string, holidays: string[]) {
    const result = { days: 0, hours: 0 }
    if (!fromDate || !toDate || toDate < fromDate) return result

    const current = new Date(`${fromDate}T00:00:00`)
    const end = new Date(`${toDate}T00:00:00`)

    while (current <= end) {
        const hours = hoursPerWeekday[current.getDay()]
        const isHoliday = holidays.includes(toIsoDate(current))

        if (hours > 0 && !isHoliday) {
            result.days++
            result.hours += hours
        }
        current.setDate(current.getDate() + 1)
    }

    return result
}

export type RuleCheck = { ok: boolean; text: string }

function addMonths(date: Date, months: number): Date {
    const copy = new Date(date)
    copy.setMonth(copy.getMonth() + months)
    return copy
}
export type RequestRules = {
    mainHolidayDays: number
    noticeMonthsMainHoliday: number
    noticeMonthsOtherHoliday: number
    mainHolidayStartMonth: number
    mainHolidayEndMonth: number
}

export const defaultRequestRules: RequestRules = {
    mainHolidayDays: 15,
    noticeMonthsMainHoliday: 3,
    noticeMonthsOtherHoliday: 1,
    mainHolidayStartMonth: 5,
    mainHolidayEndMonth: 9,
}
export function checkRequest(
    account: Account,
    fromDate: string,
    toDate: string,
    days: number,
    hours: number,
    available: number,
    today = new Date(),
    rules: RequestRules = defaultRequestRules,
): RuleCheck[] {
    const checks: RuleCheck[] = []
    const from = new Date(`${fromDate}T00:00:00`)
    const to = new Date(`${toDate}T00:00:00`)
    today = new Date(today.getTime())
    today.setHours(0, 0, 0, 0)

    // 1. The dates must make sense
    if (from < today) {
        checks.push({ ok: false, text: "You can't request days in the past" })
    } else if (days === 0) {
        checks.push({ ok: false, text: 'Pick at least one working day' })
    } else {
        checks.push({ ok: true, text: 'Weekends and public holidays are not counted' })
    }

    // 2. Notice: 3 months for main holiday (15+ days between May and September), otherwise 1 month
    if (account === 'weeks_1_5') {
        const month = from.getMonth() + 1
        const start = rules.mainHolidayStartMonth
        const end = rules.mainHolidayEndMonth

        const inMainHolidayWindow = start <= end
            ? month >= start && month <= end
            : month >= start || month <= end

        const isMainHoliday = days >= rules.mainHolidayDays
            && inMainHolidayWindow

        const months = isMainHoliday
            ? rules.noticeMonthsMainHoliday
            : rules.noticeMonthsOtherHoliday
        const noticeOk = from >= addMonths(today, months)
        checks.push({
            ok: noticeOk,
            text: noticeOk
                ? `${months}-month notice is met`
                : `Needs ${months} month${months > 1 ? 's' : ''} notice`,
        })
    } else {
        checks.push({ ok: true, text: 'The 6th week is placed at your request' })

        // 3. The 6th week can't cross 30 April (a new holiday year starts 1 May)
        const sameYear = from.getMonth() >= 4 ? from.getFullYear() : from.getFullYear() - 1
        const lastDay = new Date(sameYear + 1, 3, 30)
        if (to > lastDay) {
            checks.push({ ok: false, text: "A 6th-week request can't cross 30 April. Split it in two" })
        }
    }

    // 4. Weeks 1–5 may go up to 1 week into debt
    const allowedDebt = account === 'weeks_1_5' ? MaxDebtHours : 0
    const after = available - hours
    if (after >= 0) {
        checks.push({ ok: true, text: 'Your balance covers the request' })
    } else if (after >= -allowedDebt) {
        checks.push({ ok: true, text: `Uses ${(-after).toFixed(2)} h of holiday debt (max 1 week)` })
    } else {
        checks.push({ ok: false, text: `Not enough hours: ${(-after - allowedDebt).toFixed(2)} h short` })
    }

    return checks
}

// Hours between two times like "08:00" and "12:30"
export function partDayHours(from: string, to: string): number {
    if (!from || !to) return 0
    const [fh, fm] = from.split(':').map(Number)
    const [th, tm] = to.split(':').map(Number)
    const minutes = th * 60 + tm - (fh * 60 + fm)
    return minutes > 0 ? minutes / 60 : 0
}

// Times every half hour, e.g. "06:00", "06:30" … "20:00"
export function timeOptions(firstHour = 6, lastHour = 20): string[] {
    const times: string[] = []
    for (let h = firstHour; h <= lastHour; h++) {
        const hour = String(h).padStart(2, '0')
        times.push(`${hour}:00`)
        if (h < lastHour) times.push(`${hour}:30`)
    }
    return times
}