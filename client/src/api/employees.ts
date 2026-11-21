import type { Employee, NewEmployee } from '../types'
import { weeklyHours } from '../utils/employee'

// TODO: replace with api.api.employeesGet() when the endpoint from #27 is ready
const testEmployees: Employee[] = [
    { id: '1', fullName: 'Emma Employee', email: 'employee@test.dk', role: 'employee', employmentStart: '2024-01-01', weeklyHours: 37 },
    { id: '2', fullName: 'Anders Accounting', email: 'accounting@test.dk', role: 'accounting', employmentStart: '2020-01-01', weeklyHours: 37 },
    { id: '3', fullName: 'Søren Sørensen', email: 'soren@test.dk', role: 'employee', employmentStart: '2025-08-01', weeklyHours: 30 },
]

// Returns a Promise like a real API call, so the page won't change when we switch
// Returns a copy, like a real API call gives a new list every time
export function loadEmployees(): Promise<Employee[]> {
    return Promise.resolve([...testEmployees])
}

// TODO: replace with api.api.employeesCreate() when the endpoint from #27 is ready
export function createEmployee(input: NewEmployee): Promise<Employee> {
    const email = input.email.trim().toLowerCase()

    // Same shape as the API's 409 answer, so the panel's error handling works the same later
    if (testEmployees.some((e) => e.email.toLowerCase() === email)) {
        return Promise.reject({ error: 'An employee with this email already exists.' })
    }

    // The password is not kept here; the real server hashes it and never sends it back
    const employee: Employee = {
        id: crypto.randomUUID(),
        fullName: input.fullName.trim(),
        email,
        role: input.role,
        employmentStart: input.employmentStart,
        weeklyHours: weeklyHours(input.schedule),
    }
    testEmployees.push(employee)
    return Promise.resolve(employee)
}