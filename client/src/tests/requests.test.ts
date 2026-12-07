import { describe, expect, test } from 'bun:test'
import type { HolidayRequest, RequestStatus } from '../types'
import { canRequestCancellation, filterRequests } from '../utils/requests'

// A fixed "today", so the tests give the same result every day
const today = '2026-11-17'

// Builds a request; only the fields the filter looks at are different between tests
function makeRequest(id: string, status: RequestStatus, fromDate: string, toDate: string): HolidayRequest {
    return {
        id, account: 'weeks_1_5', fromDate, toDate, hours: 7.5, status,
        comment: null, decisionComment: null, cancellationStatus: null, cancellationReason: null,
        fromTime: null, toTime: null,
    }
}

const endsToday = makeRequest('endsToday', 'approved', '2026-11-16', '2026-11-17')
const endedYesterday = makeRequest('endedYesterday', 'approved', '2026-11-10', '2026-11-16')
const pendingLater = makeRequest('pendingLater', 'pending', '2027-01-04', '2027-01-08')
const approvedSoon = makeRequest('approvedSoon', 'approved', '2026-12-01', '2026-12-02')
const deniedLater = makeRequest('deniedLater', 'denied', '2027-02-01', '2027-02-03')
const cancelledLater = makeRequest('cancelledLater', 'cancelled', '2027-03-01', '2027-03-02')

const all = [endsToday, endedYesterday, pendingLater, approvedSoon, deniedLater, cancelledLater]

// Makes the results easy to compare
const ids = (list: HolidayRequest[]) => list.map((r) => r.id)

describe('filterRequests', () => {
    test('upcoming shows approved and pending holiday that has not ended, soonest first', () => {
        expect(ids(filterRequests(all, 'upcoming', today))).toEqual(['endsToday', 'approvedSoon', 'pendingLater'])
    })

    // Pending in the past is not upcoming
    test('a pending request that has ended is not upcoming', () => {
        const pendingOld = makeRequest('pendingOld', 'pending', '2026-11-01', '2026-11-02')
        expect(filterRequests([pendingOld], 'upcoming', today)).toEqual([])
    })

    // Boundary: the last day is today, so the holiday is still upcoming
    test('a holiday that ends today is still upcoming', () => {
        expect(ids(filterRequests([endsToday], 'upcoming', today))).toEqual(['endsToday'])
    })

    test('a holiday that ended yesterday is past, not upcoming', () => {
        expect(filterRequests([endedYesterday], 'upcoming', today)).toEqual([])
        expect(ids(filterRequests([endedYesterday], 'past', today))).toEqual(['endedYesterday'])
    })

    test('denied and cancelled are hidden from upcoming', () => {
        expect(filterRequests([deniedLater, cancelledLater], 'upcoming', today)).toEqual([])
    })

    test('denied and cancelled filters only show that status', () => {
        expect(ids(filterRequests(all, 'denied', today))).toEqual(['deniedLater'])
        expect(ids(filterRequests(all, 'cancelled', today))).toEqual(['cancelledLater'])
    })

    test('all shows every request, newest first', () => {
        expect(ids(filterRequests(all, 'all', today))).toEqual([
            'cancelledLater', 'deniedLater', 'pendingLater', 'approvedSoon', 'endsToday', 'endedYesterday',
        ])
    })

    // React state must never be changed directly
    test('does not change the original list', () => {
        const before = ids(all)
        filterRequests(all, 'upcoming', today)
        expect(ids(all)).toEqual(before)
    })
})

describe('canRequestCancellation', () => {
    test('approved holiday in the future can be cancelled', () => {
        expect(canRequestCancellation(approvedSoon, today)).toBe(true)
    })

    // A holiday that starts today has started
    test('not when it starts today', () => {
        const startsToday = makeRequest('startsToday', 'approved', today, today)
        expect(canRequestCancellation(startsToday, today)).toBe(false)
    })

    test('not when a cancellation is already pending', () => {
        const waiting = { ...approvedSoon, cancellationStatus: 'pending' as const }
        expect(canRequestCancellation(waiting, today)).toBe(false)
    })

    test('a pending request uses the normal Cancel instead', () => {
        expect(canRequestCancellation(pendingLater, today)).toBe(false)
    })
})