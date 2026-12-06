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

// Narrows account and status to our own types
export function toHolidayRequest(dto: HolidayRequestDto): HolidayRequest {
    return {
        ...dto,
        account: dto.account as Account,
        status: dto.status as RequestStatus,
        comment: dto.comment ?? null, // undefined becomes null
        decisionComment: dto.decisionComment ?? null,
        cancellationStatus: (dto.cancellationStatus ?? null) as HolidayRequest['cancellationStatus'],
        cancellationReason: dto.cancellationReason ?? null,
    }
}

// Missing optional fields become null
export function toApproval(dto: ApprovalDto): Approval {
    return {
        ...dto,
        account: dto.account as Account,
        status: dto.status as RequestStatus,
        comment: dto.comment ?? null,
        decidedAt: dto.decidedAt ?? null,
        decisionComment: dto.decisionComment ?? null,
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

    const detail = (body as { detail?: unknown })?.detail
    if (typeof detail === 'string') return [detail]
    return ['Could not send the request. Try again later.']
}