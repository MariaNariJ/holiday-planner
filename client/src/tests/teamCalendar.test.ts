import { describe, expect, test } from 'bun:test'
import type { TeamMember } from '../types'
import { absenceOn, awayCount, colleaguesAway, daysInMonth, isoWeek, isWeekend, meFirst, monthRange, parseMonth, weekGroups } from '../utils/teamCalendar'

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
describe('colleaguesAway', () => {
    const members = [
        makeMember('me', [{ fromDate: '2028-03-06', toDate: '2028-03-08', status: 'approved' }]),
        makeMember('b', [{ fromDate: '2028-03-09', toDate: '2028-03-10', status: 'pending' }]),
        makeMember('a', [{ fromDate: '2028-03-01', toDate: '2028-03-06', status: 'approved' }]),
        makeMember('c', [{ fromDate: '2028-04-01', toDate: '2028-04-03', status: 'approved' }]),
    ]

    test('leaves out my own requests', () => {
        const result = colleaguesAway(members, 'me', '2028-03-06', '2028-03-10')
        expect(result.map((c) => c.name)).not.toContain('Person me')
    })

    test('finds overlapping colleagues, soonest first', () => {
        const result = colleaguesAway(members, 'me', '2028-03-06', '2028-03-10')
        expect(result.map((c) => c.name)).toEqual(['Person a', 'Person b'])
    })

    test('leaves out holiday outside the dates', () => {
        const result = colleaguesAway(members, 'me', '2028-03-06', '2028-03-10')
        expect(result.map((c) => c.name)).not.toContain('Person c')
    })

    test('gives an empty list when nobody is away', () => {
        expect(colleaguesAway(members, 'me', '2028-05-01', '2028-05-05')).toEqual([])
    })
})
describe('parseMonth', () => {
    const today = new Date(2026, 11, 3)

    test('reads year and month from the link', () => {
        expect(parseMonth('2027-01', today)).toEqual({ year: 2027, month: 1 })
    })

    test('uses this month when missing', () => {
        expect(parseMonth(null, today)).toEqual({ year: 2026, month: 12 })
    })

    test('uses this month when wrong', () => {
        expect(parseMonth('2027-13', today)).toEqual({ year: 2026, month: 12 })
        expect(parseMonth('january', today)).toEqual({ year: 2026, month: 12 })
    })
})
describe('isoWeek', () => {
    test('1 January 2027 is still week 53 of 2026', () => {
        expect(isoWeek('2027-01-01')).toBe(53)
    })

    test('the first Monday of 2027 starts week 1', () => {
        expect(isoWeek('2027-01-04')).toBe(1)
    })

    test('Sunday belongs to the week before', () => {
        expect(isoWeek('2027-01-10')).toBe(1)
        expect(isoWeek('2027-01-11')).toBe(2)
    })
})

describe('weekGroups', () => {
    test('groups January 2027 by week', () => {
        const groups = weekGroups(daysInMonth(2027, 1))
        expect(groups.map((g) => g.week)).toEqual([53, 1, 2, 3, 4])
        expect(groups.map((g) => g.length)).toEqual([3, 7, 7, 7, 7])
    })
})