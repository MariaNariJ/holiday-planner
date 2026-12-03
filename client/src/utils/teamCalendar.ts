import type { TeamAbsence, TeamMember } from '../types'

// 3 → "03"
function pad(n: number): string {
    return String(n).padStart(2, '0')
}

// Day 0 of next month = last day of this month
function lastDayOf(year: number, month: number): number {
    return new Date(Date.UTC(year, month, 0)).getUTCDate()
}

export function monthRange(year: number, month: number): { from: string; to: string } {
    return {
        from: `${year}-${pad(month)}-01`,
        to: `${year}-${pad(month)}-${pad(lastDayOf(year, month))}`,
    }
}

export function daysInMonth(year: number, month: number): string[] {
    return Array.from(
        { length: lastDayOf(year, month) },
        (_, i) => `${year}-${pad(month)}-${pad(i + 1)}`,
    )
}

export function isWeekend(date: string): boolean {
    const day = new Date(`${date}T00:00:00Z`).getUTCDay()
    return day === 0 || day === 6
}

export function absenceOn(member: TeamMember, date: string): TeamAbsence | undefined {
    return member.absences.find(a => a.fromDate <= date && a.toDate >= date)
}

export function awayCount(members: TeamMember[], date: string): number {
    return members.filter(m => absenceOn(m, date)).length
}

export function meFirst(members: TeamMember[], myId: string): TeamMember[] {
    const me = members.filter(m => m.id === myId)
    const others = members.filter(m => m.id !== myId)
    return [...me, ...others]
}

export type ColleagueAway = {
    name: string
    fromDate: string
    toDate: string
    status: TeamAbsence['status']
}

// Not me, soonest first
export function colleaguesAway(
    members: TeamMember[],
    myId: string | null,
    from: string,
    to: string,
): ColleagueAway[] {
    return members
        .filter((m) => m.id !== myId)
        .flatMap((m) =>
            m.absences
                .filter((a) => a.fromDate <= to && a.toDate >= from)
                .map((a) => ({ name: m.fullName, fromDate: a.fromDate, toDate: a.toDate, status: a.status })),
        )
        .sort((a, b) => a.fromDate.localeCompare(b.fromDate))
}

// "2027-01"; this month if missing or wrong
export function parseMonth(value: string | null, today = new Date()): { year: number; month: number } {
    const match = value?.match(/^(\d{4})-(\d{2})$/)
    const month = match ? Number(match[2]) : 0
    if (match && month >= 1 && month <= 12) return { year: Number(match[1]), month }
    return { year: today.getFullYear(), month: today.getMonth() + 1 }
}

// ISO week, used in Denmark
export function isoWeek(date: string): number {
    const d = new Date(`${date}T00:00:00Z`)
    const day = d.getUTCDay() || 7
    // The week's Thursday decides the year
    d.setUTCDate(d.getUTCDate() + 4 - day)
    const yearStart = Date.UTC(d.getUTCFullYear(), 0, 1)
    return Math.ceil(((d.getTime() - yearStart) / 86400000 + 1) / 7)
}

export function weekGroups(days: string[]): { week: number; length: number }[] {
    const groups: { week: number; length: number }[] = []
    for (const date of days) {
        const week = isoWeek(date)
        const last = groups.at(-1)
        if (last && last.week === week) last.length++
        else groups.push({ week, length: 1 })
    }
    return groups
}