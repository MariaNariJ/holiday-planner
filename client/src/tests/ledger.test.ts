import { describe, expect, test } from 'bun:test'
import { formatMonth, toLedgerMonth } from '../utils/ledger'

describe('toLedgerMonth', () => {
    test('missing numbers become 0', () => {
        expect(toLedgerMonth({ month: '2026-09-01', earned: 15.39 })).toEqual({
            month: '2026-09-01',
            earned: 15.39,
            used: 0,
            expired: 0,
            transferred: 0,
            balance: 0,
        })
    })
})

describe('formatMonth', () => {
    test('shows the month name and year', () => {
        expect(formatMonth('2026-09-01')).toBe('September 2026')
    })
})