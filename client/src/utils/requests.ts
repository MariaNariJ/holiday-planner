import type { HolidayRequest } from '../types'
import { toIsoDate } from './holiday'

export type RequestFilter = 'upcoming' | 'past' | 'denied' | 'cancelled' | 'all'

// Text on the filter buttons, in the order they are shown
export const filterLabels: Record<RequestFilter, string> = {
    upcoming: 'Upcoming',
    past: 'Past',
    denied: 'Denied',
    cancelled: 'Cancelled',
    all: 'All',
}

export function todayIso(): string {
    return toIsoDate(new Date())
}

export function filterRequests(requests: HolidayRequest[], filter: RequestFilter, today: string): HolidayRequest[] {
    // "yyyy-mm-dd" strings sort the same way as the dates, so we can compare them directly
    const matches = requests.filter((r) => {
        switch (filter) {
            case 'upcoming':
                return (r.status === 'approved' || r.status === 'pending') && r.toDate >= today
            case 'past':
                return r.status === 'approved' && r.toDate < today
            case 'denied':
            case 'cancelled':
                return r.status === filter
            case 'all':
                return true
        }
    })

    return filter === 'upcoming'
        ? matches.sort((a, b) => a.fromDate.localeCompare(b.fromDate))
        : matches.sort((a, b) => b.fromDate.localeCompare(a.fromDate))
}

export function canRequestCancellation(r: HolidayRequest, today: string): boolean {
    return r.status === 'approved' && r.fromDate > today && r.cancellationStatus !== 'pending'
}