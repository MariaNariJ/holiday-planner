import type { WeekSchedule, WorkSchedulePeriod } from '../types'
import { validateSchedule } from './employee'
import { formatDate } from './format'

export type PeriodStatus = 'current' | 'upcoming' | 'past'

// Current from the API, the rest from the dates
export function periodStatus(period: WorkSchedulePeriod, today: string): PeriodStatus {
    if (period.isCurrent) return 'current'
    return period.validFrom > today ? 'upcoming' : 'past'
}

export type PeriodErrors = { validFrom?: string; schedule?: string }

// Same rules as the API, so the user sees them before saving
export function validatePeriod(
    validFrom: string,
    schedule: WeekSchedule,
    latestValidFrom: string | undefined,
): PeriodErrors {
    const errors: PeriodErrors = {}

    if (validFrom === '') {
        errors.validFrom = 'Choose a start date.'
    } else if (latestValidFrom && validFrom <= latestValidFrom) {
        // New periods can only go at the end
        errors.validFrom = `Must start after ${formatDate(latestValidFrom)}, when the latest period starts.`
    }

    const scheduleError = validateSchedule(schedule)
    if (scheduleError) errors.schedule = scheduleError

    return errors
}