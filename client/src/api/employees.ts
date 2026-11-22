import { api } from './client'
import type { UserDto } from './api'
import type { Employee, NewEmployee, Role } from '../types'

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