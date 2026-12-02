import { api } from './client'
import type { TeamAbsenceDto, TeamMemberDto } from './api'
import type { TeamAbsence, TeamMember } from '../types'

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