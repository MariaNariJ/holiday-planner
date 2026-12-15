import type { Account, Role } from '../types'

const dateFormat = new Intl.DateTimeFormat('en-GB', {
    day: 'numeric',
    month: 'short',
    year: 'numeric',
})

// "29 Dec 2026" or "29–30 Dec 2026"
export function formatDateRange(from: string, to: string): string {
    return dateFormat.formatRange(new Date(from), new Date(to))
}

export const accountLabel: Record<Account, string> = {
    weeks_1_5: 'Weeks 1–5',
    week_6: '6th holiday week',
}

export const roleLabel: Record<Role, string> = {
    employee: 'Employee',
    accounting: 'Accounting',
    system_owner: 'System owner',
}

// "1 Jan 2024" instead of "2024-01-01"
export function formatDate(iso: string): string {
    return dateFormat.format(new Date(iso))
}

// Full-time status follows the configured weekly hours
export function workTime(weeklyHours: number, fullTimeWeeklyHours = 37): string {
    return weeklyHours >= fullTimeWeeklyHours
        ? 'Full-time'
        : `Part-time (${weeklyHours} h/week)`
}