import { describe, expect, test } from 'bun:test'
import type { NewEmployee } from '../types'
import { dayHours, defaultSchedule, validateEmployee, weeklyHours } from '../utils/employee'

// A valid employee; each test changes one field to check one rule
const valid: NewEmployee = {
    fullName: 'Søren Sørensen',
    email: 'soren@businessesbjerg.com',
    role: 'employee',
    employmentStart: '2025-08-01',
    schedule: defaultSchedule,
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

    // Work schedule
    test('a day off is allowed', () => {
        const schedule = { ...defaultSchedule, friday: null }
        expect(validateEmployee({ ...valid, schedule }).schedule).toBeUndefined()
    })

    test('a schedule with no working days is not allowed', () => {
        const schedule = { monday: null, tuesday: null, wednesday: null, thursday: null, friday: null }
        expect(validateEmployee({ ...valid, schedule }).schedule).toBeDefined()
    })

    test.each([
        ['15:30', '08:00'], // end before start
        ['08:00', '08:00'], // end equal to start
        ['', '15:30'], // start not filled in
    ])('from %p to %p is not allowed', (from, to) => {
        const schedule = { ...defaultSchedule, monday: { from, to } }
        expect(validateEmployee({ ...valid, schedule }).schedule).toBeDefined()
    })

    // Boundary values around 12 characters
    test('a password of 11 characters is too short', () => {
        expect(validateEmployee({ ...valid, temporaryPassword: 'a'.repeat(11) }).temporaryPassword).toBeDefined()
    })

    test('a password of 12 characters is long enough', () => {
        expect(validateEmployee({ ...valid, temporaryPassword: 'a'.repeat(12) }).temporaryPassword).toBeUndefined()
    })
    test('an incorrect company domain is rejected', () => {
        expect(validateEmployee({
            ...valid, email: 'soren@example.com'
        }).email).toBeDefined()
    })
})

describe('hours from the schedule', () => {
    test('08:00 to 15:30 is 7.5 hours', () => {
        expect(dayHours({ from: '08:00', to: '15:30' })).toBe(7.5)
    })

    test('a day off is 0 hours', () => {
        expect(dayHours(null)).toBe(0)
    })

    test('the normal Business Esbjerg week is 37 hours', () => {
        expect(weeklyHours(defaultSchedule)).toBe(37)
    })

    test('without Friday it is 30 hours', () => {
        expect(weeklyHours({ ...defaultSchedule, friday: null })).toBe(30)
    })
})