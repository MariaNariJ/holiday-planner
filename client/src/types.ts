export type Account = 'weeks_1_5' | 'week_6'
export type RequestStatus = 'pending' | 'approved' | 'denied' | 'cancelled'

export type HolidayRequest = {
    id: string
    account: Account
    fromDate: string   // "2026-12-29"
    toDate: string
    hours: number
    status: RequestStatus
}