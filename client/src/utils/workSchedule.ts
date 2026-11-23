import type { WorkSchedulePeriod } from '../types'

export type PeriodStatus = 'current' | 'upcoming' | 'past'

// Current from the API, the rest from the dates
export function periodStatus(period: WorkSchedulePeriod, today: string): PeriodStatus {
    if (period.isCurrent) return 'current'
    return period.validFrom > today ? 'upcoming' : 'past'
}