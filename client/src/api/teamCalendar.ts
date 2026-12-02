import { api } from './client'
import type { TeamAbsenceDto, TeamMemberDto } from './api'
import type { DayOff, TeamAbsence, TeamMember } from '../types'

// Map one period away
function toTeamAbsence(dto: TeamAbsenceDto): TeamAbsence {
    return {
        fromDate: dto.fromDate,
        toDate: dto.toDate,
        status: dto.status as TeamAbsence['status'],
    }
}

// Map one employee
function toTeamMember(dto: TeamMemberDto): TeamMember {
    return {
        id: dto.id,
        fullName: dto.fullName,
        absences: dto.absences.map(toTeamAbsence),
    }
}

// Who is away between two dates
export async function loadTeamCalendar(from: string, to: string): Promise<TeamMember[]> {
    const response = await api.api.teamCalendarGet({ from, to })
    return response.data.map(toTeamMember)
}

// Public holidays and company days off in a year
export async function loadDaysOff(year: number): Promise<DayOff[]> {
    const response = await api.api.publicHolidaysGet({ year })
    return response.data.map((d) => ({ date: d.date ?? '', name: d.name ?? '' }))
}