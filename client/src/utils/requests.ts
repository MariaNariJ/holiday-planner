import type { HolidayRequest } from '../types'

export type RequestFilter = 'upcoming' | 'past' | 'denied' | 'cancelled' | 'all'

// Text on the filter buttons, in the order they are shown
export const filterLabels: Record<RequestFilter, string> = {
    upcoming: 'Upcoming',
    past: 'Past',
    denied: 'Denied',
    cancelled: 'Cancelled',
    all: 'All',
}

// Today as "yyyy-mm-dd" in local time, the same format as the request dates
export function todayIso(): string {
    const now = new Date()
    const month = String(now.getMonth() + 1).padStart(2, '0')
    const day = String(now.getDate()).padStart(2, '0')
    return `${now.getFullYear()}-${month}-${day}`
}

// Returns the requests that match the filter, sorted for that filter
export function filterRequests(requests: HolidayRequest[], filter: RequestFilter, today: string): HolidayRequest[] {
    // "yyyy-mm-dd" strings sort the same way as the dates, so we can compare them directly
    const matches = requests.filter((r) => {
        switch (filter) {
            case 'upcoming':
                // Approved or waiting, not ended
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

    // Upcoming: the next holiday first. Everything else: newest first.
    return filter === 'upcoming'
        ? matches.sort((a, b) => a.fromDate.localeCompare(b.fromDate))
        : matches.sort((a, b) => b.fromDate.localeCompare(a.fromDate))
}

// Approved, not started, and no cancellation waiting
export function canRequestCancellation(r: HolidayRequest, today: string): boolean {
    return r.status === 'approved' && r.fromDate > today && r.cancellationStatus !== 'pending'
}