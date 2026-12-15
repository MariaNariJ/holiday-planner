import { describe, expect, test } from 'bun:test'
import {
    calculateHolidayHours,
    checkRequest,
    getWeeklyHours,
    defaultRequestRules,
    partDayHours,
    timeOptions,
} from '../utils/holiday'
import type { WorkSchedulePeriod } from '../types'

const fullTime: WorkSchedulePeriod = {
    id: 'full-time',
    validFrom: '2026-01-01',
    validTo: null,
    isCurrent: true,
    monday: { from: '08:00', to: '15:30' },
    tuesday: { from: '08:00', to: '15:30' },
    wednesday: { from: '08:00', to: '15:30' },
    thursday: { from: '08:00', to: '15:30' },
    friday: { from: '08:00', to: '15:00' },
}

const partTime: WorkSchedulePeriod = {
    ...fullTime,
    id: 'part-time',
    monday: { from: '08:00', to: '12:00' },
    tuesday: { from: '08:00', to: '12:00' },
    wednesday: { from: '08:00', to: '12:00' },
    thursday: { from: '08:00', to: '12:00' },
    friday: null,
}

const rules = {
    ...defaultRequestRules,
    maxDebtDays: 5,
}

// December 2026: Mon 7 – Fri 11 is a full week, Sat 12 – Sun 13 is a weekend, Mon 21 – Thu 24 is before Christmas
describe('calculateHolidayHours', () => {
    test('a full week costs 5 days and 37 hours', () => {
        expect(calculateHolidayHours(
            '2026-12-07', '2026-12-11', [], [fullTime]
        )).toEqual({ days: 5, hours: 37 })
    })

    test('a weekend costs nothing', () => {
        expect(calculateHolidayHours(
            '2026-12-12', '2026-12-13', [], [fullTime]
        )).toEqual({ days: 0, hours: 0 })
    })

    test('a public holiday or company day off is skipped', () => {
        expect(calculateHolidayHours(
            '2026-12-21', '2026-12-24',
            ['2026-12-24'], [fullTime]
        )).toEqual({ days: 3, hours: 22.5 })
    })

    test('without the day in the list it costs hours', () => {
        expect(calculateHolidayHours(
            '2026-12-21', '2026-12-24', [], [fullTime]
        )).toEqual({ days: 4, hours: 30 })
    })

    test('a last day before the first day costs nothing', () => {
        expect(calculateHolidayHours(
            '2026-12-11', '2026-12-07', [], [fullTime]
        )).toEqual({ days: 0, hours: 0 })
    })

    test('part-time employees use their own schedule', () => {
        expect(calculateHolidayHours(
            '2026-12-07', '2026-12-11', [], [partTime]
        )).toEqual({ days: 4, hours: 16 })
    })

    test('uses the applicable schedule when it changes', () => {
        const oldSchedule = {
            ...fullTime,
            validTo: '2026-12-08',
            isCurrent: false,
        }

        const newSchedule = {
            ...partTime,
            validFrom: '2026-12-09',
        }

        expect(calculateHolidayHours(
            '2026-12-07', '2026-12-11', [],
            [oldSchedule, newSchedule]
        )).toEqual({ days: 4, hours: 23 })
    })
})

describe('getWeeklyHours', () => {
    test('full-time schedule has 37 hours', () => {
        expect(getWeeklyHours(
            '2026-12-07', [fullTime]
        )).toBe(37)
    })

    test('part-time schedule has 16 hours', () => {
        expect(getWeeklyHours(
            '2026-12-07', [partTime]
        )).toBe(16)
    })
})

describe('checkRequest debt', () => {
    const today = new Date(2026, 11, 3)

    test('weeks 1–5 may use up to one week of debt', () => {
        const checks = checkRequest(
            'weeks_1_5', '2027-03-01', '2027-03-05',
            5, 37, 10, today, rules, 37
        )
        expect(checks.at(-1)?.ok).toBe(true)
    })

    test('more than one week of debt is refused', () => {
        const checks = checkRequest(
            'weeks_1_5', '2027-03-01', '2027-03-08',
            6, 44.5, 0, today, rules, 37
        )
        expect(checks.at(-1)?.ok).toBe(false)
    })

    test('week 6 cannot go into debt', () => {
        const checks = checkRequest(
            'week_6', '2027-03-01', '2027-03-01',
            1, 7.5, 0, today, rules, 37
        )
        expect(checks.at(-1)?.ok).toBe(false)
    })

    test('part-time debt is limited by weekly hours', () => {
        const checks = checkRequest(
            'weeks_1_5', '2027-03-01', '2027-03-08',
            5, 20, 0, today, rules, 16
        )
        expect(checks.at(-1)?.ok).toBe(false)
    })

    test('a configurable zero debt limit prevents debt', () => {
        const checks = checkRequest(
            'weeks_1_5', '2027-03-01', '2027-03-01',
            1, 7.5, 0, today,
            { ...rules, maxDebtDays: 0 }, 37
        )
        expect(checks.at(-1)?.ok).toBe(false)
    })
})
describe('configurable holiday rules', () => {
    const today = new Date(2026, 11, 3)

    test('uses the configured notice period', () => {
        const checks = checkRequest(
            'weeks_1_5', '2027-01-15', '2027-01-15',
            1, 7.5, 37, today,
            { ...rules, noticeMonthsOtherHoliday: 2 }, 37
        )

        expect(checks[1].ok).toBe(false)
    })

    test('notice handles the end of a month correctly', () => {
        const checks = checkRequest(
            'weeks_1_5', '2027-02-28', '2027-03-01',
            1, 7.5, 37, new Date(2027, 0, 31),
            rules, 37
        )

        expect(checks[1].ok).toBe(true)
    })

    test('week 6 cannot cross its configured deadline', () => {
        const checks = checkRequest(
            'week_6', '2027-06-29', '2027-07-01',
            3, 22.5, 37, today,
            { ...rules, week6Deadline: '2027-06-30' }, 37
        )

        expect(checks.every(c => c.ok)).toBe(false)
    })

    test('week 6 can end on its configured deadline', () => {
        const checks = checkRequest(
            'week_6', '2027-06-29', '2027-06-30',
            2, 15, 37, today,
            { ...rules, week6Deadline: '2027-06-30' }, 37
        )

        expect(checks.every(c => c.ok)).toBe(true)
    })
})
describe('partDayHours', () => {
    test('half a day', () => {
        expect(partDayHours('08:00', '12:00')).toBe(4)
    })

    test('works with minutes', () => {
        expect(partDayHours('08:00', '11:30')).toBe(3.5)
    })

    test('to before from gives 0', () => {
        expect(partDayHours('12:00', '08:00')).toBe(0)
    })

    test('missing time gives 0', () => {
        expect(partDayHours('', '12:00')).toBe(0)
    })
})

describe('timeOptions', () => {
    test('every half hour from 06:00 to 20:00', () => {
        const times = timeOptions()
        expect(times[0]).toBe('06:00')
        expect(times[1]).toBe('06:30')
        expect(times.at(-1)).toBe('20:00')
    })
})