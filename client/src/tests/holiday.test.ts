import { describe, expect, test } from 'bun:test'
import { calculateHolidayHours, checkRequest } from '../utils/holiday'

// December 2026: Mon 7 – Fri 11 is a full week, Sat 12 – Sun 13 is a weekend, Mon 21 – Thu 24 is before Christmas
describe('calculateHolidayHours', () => {
    test('a full week costs 5 days and 37 hours', () => {
        expect(calculateHolidayHours('2026-12-07', '2026-12-11', [])).toEqual({ days: 5, hours: 37 })
    })

    test('a weekend costs nothing', () => {
        expect(calculateHolidayHours('2026-12-12', '2026-12-13', [])).toEqual({ days: 0, hours: 0 })
    })

    test('a public holiday or company day off in the list is skipped', () => {
        expect(calculateHolidayHours('2026-12-21', '2026-12-24', ['2026-12-24'])).toEqual({ days: 3, hours: 22.5 })
    })

    test('without the day in the list it costs hours', () => {
        expect(calculateHolidayHours('2026-12-21', '2026-12-24', [])).toEqual({ days: 4, hours: 30 })
    })

    test('a last day before the first day costs nothing', () => {
        expect(calculateHolidayHours('2026-12-11', '2026-12-07', [])).toEqual({ days: 0, hours: 0 })
    })
})
describe('checkRequest debt', () => {
    const today = new Date(2026, 11, 3)

    test('weeks 1–5 may use up to one week of debt', () => {
        const checks = checkRequest('weeks_1_5', '2027-03-01', '2027-03-05', 5, 37, 10, today)
        expect(checks.at(-1)?.ok).toBe(true)
    })

    test('more than one week of debt is refused', () => {
        const checks = checkRequest('weeks_1_5', '2027-03-01', '2027-03-08', 6, 44.5, 0, today)
        expect(checks.at(-1)?.ok).toBe(false)
    })

    test('week 6 cannot go into debt', () => {
        const checks = checkRequest('week_6', '2027-03-01', '2027-03-01', 1, 7.5, 0, today)
        expect(checks.at(-1)?.ok).toBe(false)
    })
})