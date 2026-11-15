import type { Employee } from '../types'

// TODO: replace with api.api.employeesGet() 
const testEmployees: Employee[] = [
    { id: '1', fullName: 'Emma Employee', email: 'employee@test.dk', role: 'employee', employmentStart: '2024-01-01', weeklyHours: 37 },
    { id: '2', fullName: 'Anders Accounting', email: 'accounting@test.dk', role: 'accounting', employmentStart: '2020-01-01', weeklyHours: 37 },
    { id: '3', fullName: 'Søren Sørensen', email: 'soren@test.dk', role: 'employee', employmentStart: '2025-08-01', weeklyHours: 30 },
]

export function loadEmployees(): Promise<Employee[]> {
    return Promise.resolve(testEmployees)
}