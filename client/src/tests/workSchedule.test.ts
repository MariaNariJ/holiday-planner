import { describe, expect, test } from 'bun:test'
import type { WorkSchedulePeriod } from '../types'
import { periodStatus } from '../utils/workSchedule'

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