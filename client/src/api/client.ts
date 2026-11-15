import { Api, type ApprovalDto, type HolidayRequestDto } from './api'
import type { Account, Approval, HolidayRequest, RequestStatus } from '../types'

// Empty baseUrl so calls go to /api/... and the Vite proxy forwards them to the backend.
export const api = new Api({
    baseUrl: import.meta.env.VITE_API_URL || '',
    baseApiParams: {
        secure: true
    },
    securityWorker: () => {
        const token = sessionStorage.getItem('token')

        return token
            ? { headers: { Authorization: `Bearer ${token}` } }
            : {}
    }
})

// The server only sends these values (the database checks them), so it is safe to narrow the types.
export function toHolidayRequest(dto: HolidayRequestDto): HolidayRequest {
    return { ...dto, account: dto.account as Account, status: dto.status as RequestStatus }
}

// ApprovalDto still has optional fields; fall back to safe values until the DTO marks them required.
export function toApproval(dto: ApprovalDto): Approval {
    return {
        id: dto.id ?? '',
        employeeName: dto.employeeName ?? 'Unknown',
        account: (dto.account ?? 'weeks_1_5') as Account,
        fromDate: dto.fromDate ?? '',
        toDate: dto.toDate ?? '',
        hours: dto.hours ?? 0,
        status: (dto.status ?? 'pending') as RequestStatus,
        comment: dto.comment ?? null,
    }
}
// Turns an error from the API into readable messages.
// Our rules send { errors: [...] }, ASP.NET validation sends { errors: { Field: [...] } }.
export function readServerErrors(error: unknown): string[] {
    const body = (error as { error?: unknown })?.error
    if (typeof body === 'string') return [body]

    const errors = (body as { errors?: unknown })?.errors
    if (Array.isArray(errors)) return errors as string[]
    if (errors && typeof errors === 'object') return Object.values(errors).flat() as string[]

    return ['Could not send the request. Try again later.']
}