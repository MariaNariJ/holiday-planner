import { describe, expect, test } from 'bun:test'
import type { TeamMember } from '../types'
import { absenceOn, awayCount, daysInMonth, isWeekend, meFirst, monthRange } from '../utils/teamCalendar'

// One employee with some periods away
function makeMember(id: string, absences: TeamMember['absences'] = []): TeamMember {
    return { id, fullName: `Person ${id}`, absences }
}

describe('monthRange', () => {
    test('gives first and last date', () => {
        expect(monthRange(2028, 3)).toEqual({ from: '2028-03-01', to: '2028-03-31' })
    })

    test('knows leap years', () => {
        expect(monthRange(2028, 2).to).toBe('2028-02-29')
        expect(monthRange(2027, 2).to).toBe('2027-02-28')
    })

    test('works for December', () => {
        expect(monthRange(2027, 12)).toEqual({ from: '2027-12-01', to: '2027-12-31' })
    })
})

describe('daysInMonth', () => {
    test('lists every date', () => {
        const days = daysInMonth(2028, 3)
        expect(days.length).toBe(31)
        expect(days[0]).toBe('2028-03-01')
        expect(days[30]).toBe('2028-03-31')
    })
})

describe('isWeekend', () => {
    test('Saturday and Sunday are weekend', () => {
        expect(isWeekend('2028-03-04')).toBe(true)
        expect(isWeekend('2028-03-05')).toBe(true)
    })

    test('Monday is not', () => {
        expect(isWeekend('2028-03-06')).toBe(false)
    })
})

describe('absenceOn', () => {
    const member = makeMember('a', [{ fromDate: '2028-02-28', toDate: '2028-03-02', status: 'approved' }])

    test('finds the first and last day', () => {
        expect(absenceOn(member, '2028-02-28')?.status).toBe('approved')
        expect(absenceOn(member, '2028-03-02')?.status).toBe('approved')
    })

    test('works across the month boundary', () => {
        expect(absenceOn(member, '2028-03-01')).toBeDefined()
    })

    test('nothing the day after', () => {
        expect(absenceOn(member, '2028-03-03')).toBeUndefined()
    })
})

describe('awayCount', () => {
    test('counts people away on a date', () => {
        const members = [
            makeMember('a', [{ fromDate: '2028-03-06', toDate: '2028-03-08', status: 'approved' }]),
            makeMember('b', [{ fromDate: '2028-03-07', toDate: '2028-03-07', status: 'pending' }]),
            makeMember('c'),
        ]
        expect(awayCount(members, '2028-03-06')).toBe(1)
        expect(awayCount(members, '2028-03-07')).toBe(2)
        expect(awayCount(members, '2028-03-09')).toBe(0)
    })
})

describe('meFirst', () => {
    test('puts my row first and keeps the rest in order', () => {
        const members = [makeMember('a'), makeMember('b'), makeMember('me'), makeMember('c')]
        expect(meFirst(members, 'me').map(m => m.id)).toEqual(['me', 'a', 'b', 'c'])
    })

    test('works when I am not in the list', () => {
        const members = [makeMember('a'), makeMember('b')]
        expect(meFirst(members, 'me').map(m => m.id)).toEqual(['a', 'b'])
    })
})