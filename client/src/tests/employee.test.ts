import { describe, expect, test } from 'bun:test'
import type { NewEmployee } from '../types'
import { validateEmployee } from '../utils/employee'

// A valid employee; each test changes one field to check one rule
const valid: NewEmployee = {
    fullName: 'Søren Sørensen',
    email: 'soren@test.dk',
    role: 'employee',
    employmentStart: '2025-08-01',
    weeklyHours: 37,
    temporaryPassword: 'long-enough-pw',
}

describe('validateEmployee', () => {
    test('a valid employee has no errors', () => {
        expect(validateEmployee(valid)).toEqual({})
    })

    test('a name with only spaces is missing', () => {
        expect(validateEmployee({ ...valid, fullName: '   ' }).fullName).toBeDefined()
    })

    test('an email without @ is invalid', () => {
        expect(validateEmployee({ ...valid, email: 'soren.test.dk' }).email).toBeDefined()
    })

    test('a start date is required', () => {
        expect(validateEmployee({ ...valid, employmentStart: '' }).employmentStart).toBeDefined()
    })

    // Boundary values around 0 and 37
    test.each([0, 38, Number.NaN])('%p weekly hours is not allowed', (hours) => {
        expect(validateEmployee({ ...valid, weeklyHours: hours }).weeklyHours).toBeDefined()
    })

    test.each([0.5, 18.5, 37])('%p weekly hours is allowed', (hours) => {
        expect(validateEmployee({ ...valid, weeklyHours: hours }).weeklyHours).toBeUndefined()
    })

    // Boundary values around 12 characters
    test('a password of 11 characters is too short', () => {
        expect(validateEmployee({ ...valid, temporaryPassword: 'a'.repeat(11) }).temporaryPassword).toBeDefined()
    })

    test('a password of 12 characters is long enough', () => {
        expect(validateEmployee({ ...valid, temporaryPassword: 'a'.repeat(12) }).temporaryPassword).toBeUndefined()
    })
})