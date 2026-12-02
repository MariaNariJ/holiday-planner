import type { TeamAbsence, TeamMember } from '../types'

// Two digits, e.g. 3 → "03"
function pad(n: number): string {
    return String(n).padStart(2, '0')
}

// Last day number in a month (month 1-12)
function lastDayOf(year: number, month: number): number {
    return new Date(Date.UTC(year, month, 0)).getUTCDate()
}

// First and last date of a month
export function monthRange(year: number, month: number): { from: string; to: string } {
    return {
        from: `${year}-${pad(month)}-01`,
        to: `${year}-${pad(month)}-${pad(lastDayOf(year, month))}`,
    }
}

// Every date in a month
export function daysInMonth(year: number, month: number): string[] {
    return Array.from(
        { length: lastDayOf(year, month) },
        (_, i) => `${year}-${pad(month)}-${pad(i + 1)}`,
    )
}

// Saturday or Sunday
export function isWeekend(date: string): boolean {
    const day = new Date(`${date}T00:00:00Z`).getUTCDay()
    return day === 0 || day === 6
}

// The period away on a date, if any
export function absenceOn(member: TeamMember, date: string): TeamAbsence | undefined {
    return member.absences.find(a => a.fromDate <= date && a.toDate >= date)
}

// How many are away on a date
export function awayCount(members: TeamMember[], date: string): number {
    return members.filter(m => absenceOn(m, date)).length
}

// Own row first, the rest keep their order
export function meFirst(members: TeamMember[], myId: string): TeamMember[] {
    const me = members.filter(m => m.id === myId)
    const others = members.filter(m => m.id !== myId)
    return [...me, ...others]
}
