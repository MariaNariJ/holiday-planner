import type { LedgerMonthDto } from '../api/api'

export type LedgerMonth = {
    month: string
    earned: number
    used: number
    expired: number
    transferred: number
    balance: number
}

export type Ledger = {
    upTo: string
    weeks1To5: LedgerMonth[]
    week6: LedgerMonth[]
}

// The generated type makes every field optional; a missing number is shown as 0.
export function toLedgerMonth(m: LedgerMonthDto): LedgerMonth {
    return {
        month: m.month ?? '',
        earned: m.earned ?? 0,
        used: m.used ?? 0,
        expired: m.expired ?? 0,
        transferred: m.transferred ?? 0,
        balance: m.balance ?? 0,
    }
}

// "2026-09-01" → "September 2026"
export function formatMonth(month: string): string {
    return new Date(`${month}T00:00:00`).toLocaleDateString('en-GB', { month: 'long', year: 'numeric' })
}