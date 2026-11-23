import { api } from './client'
import type { UserDto, WorkScheduleDto } from './api'
import type { Employee, NewEmployee, Role, WeekSchedule, WorkSchedulePeriod } from '../types'

// Narrows the role to our own type
function toEmployee(dto: UserDto): Employee {
    return { ...dto, role: dto.role as Role }
}

export async function loadEmployees(): Promise<Employee[]> {
    const res = await api.api.usersGetAll()
    return res.data.map(toEmployee)
}

// The server hashes the password, saves the first work schedule and calculates the weekly hours
export async function createEmployee(input: NewEmployee): Promise<Employee> {
    const res = await api.api.usersCreate({
        ...input,
        fullName: input.fullName.trim(),
        email: input.email.trim(),
    })
    return toEmployee(res.data)
}
// One employee; no single-user endpoint yet, so we search the list
export async function loadEmployee(id: string): Promise<Employee | undefined> {
    const list = await loadEmployees()
    return list.find((e) => e.id === id)
}

// Missing days and end date become null
function toWorkSchedulePeriod(dto: WorkScheduleDto): WorkSchedulePeriod {
    return {
        id: dto.id,
        validFrom: dto.validFrom,
        validTo: dto.validTo ?? null,
        isCurrent: dto.isCurrent,
        monday: dto.monday ?? null,
        tuesday: dto.tuesday ?? null,
        wednesday: dto.wednesday ?? null,
        thursday: dto.thursday ?? null,
        friday: dto.friday ?? null,
    }
}

// Work schedule periods, newest first
export async function loadWorkSchedules(userId: string): Promise<WorkSchedulePeriod[]> {
    const res = await api.api.workSchedulesGet(userId)
    return res.data.map(toWorkSchedulePeriod)
}
// Logged-in user's own periods, newest first
export async function loadMyWorkSchedules(): Promise<WorkSchedulePeriod[]> {
    const res = await api.api.workSchedulesGetMine()
    return res.data.map(toWorkSchedulePeriod)
}
// Saves a new period; returns it in the same shape as the history
export async function addWorkSchedule(
    userId: string,
    validFrom: string,
    schedule: WeekSchedule,
): Promise<WorkSchedulePeriod> {
    const res = await api.api.workSchedulesCreate(userId, { validFrom, ...schedule })
    return toWorkSchedulePeriod(res.data)
}