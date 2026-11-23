import { describe, expect, test } from 'bun:test'
import type { WeekSchedule, WorkSchedulePeriod } from '../types'
import { periodStatus, validatePeriod } from '../utils/workSchedule'

// Fixed date, same result every day
const today = '2026-11-23'

// Only dates and isCurrent matter here
function makePeriod(validFrom: string, isCurrent: boolean): WorkSchedulePeriod {
    const day = { from: '08:00', to: '15:24' }
    return {
        id: validFrom, validFrom, validTo: null, isCurrent,
        monday: day, tuesday: day, wednesday: day, thursday: day, friday: day,
    }
}

describe('periodStatus', () => {
    test('isCurrent from the API wins', () => {
        expect(periodStatus(makePeriod('2024-01-01', true), today)).toBe('current')
    })

    test('a period that starts after today is upcoming', () => {
        expect(periodStatus(makePeriod('2027-01-01', false), today)).toBe('upcoming')
    })

    test('an old period that is not current is past', () => {
        expect(periodStatus(makePeriod('2020-01-01', false), today)).toBe('past')
    })

    // Boundary: starts today but API says not current
    test('a period starting today that is not current is past', () => {
        expect(periodStatus(makePeriod('2026-11-23', false), today)).toBe('past')
    })
})

describe('validatePeriod', () => {
    // Only Monday works
    const week: WeekSchedule = {
        monday: { from: '08:00', to: '12:00' },
        tuesday: null, wednesday: null, thursday: null, friday: null,
    }

    test('a date after the latest period is fine', () => {
        expect(validatePeriod('2027-02-01', week, '2027-01-01')).toEqual({})
    })

    // Boundary: same day as the latest is not allowed
    test('the same start date as the latest period is refused', () => {
        expect(validatePeriod('2027-01-01', week, '2027-01-01').validFrom).toBeDefined()
    })

    test('any date is fine when there are no periods yet', () => {
        expect(validatePeriod('2020-01-01', week, undefined)).toEqual({})
    })

    test('an empty date and no working days give two errors', () => {
        const none: WeekSchedule = {
            monday: null, tuesday: null, wednesday: null, thursday: null, friday: null,
        }
        const errors = validatePeriod('', none, undefined)
        expect(errors.validFrom).toBeDefined()
        expect(errors.schedule).toBeDefined()
    })
})