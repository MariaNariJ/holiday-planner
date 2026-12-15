import { describe, expect, test } from 'bun:test'
import { formatDate, workTime } from '../utils/format'
describe('workTime', () => {
    test('37 hours a week is full-time', () => {
        expect(workTime(37)).toBe('Full-time')
    })

    test('fewer than 37 hours is part-time and shows the hours', () => {
        expect(workTime(30)).toBe('Part-time (30 h/week)')
    })

    // Edge case: overtime contracts should not show as part-time
    test('more than 37 hours still counts as full-time', () => {
        expect(workTime(40)).toBe('Full-time')
    })
    test('37 hours is part-time when full-time is 40 hours', () => {
        expect(workTime(37, 40)).toBe('Part-time (37 h/week)')
    })

    test('40 hours is full-time under a 40-hour rule', () => {
        expect(workTime(40, 40)).toBe('Full-time')
    })
})

describe('formatDate', () => {
    test('shows day, short month and year', () => {
        expect(formatDate('2024-01-01')).toBe('1 Jan 2024')
    })
})