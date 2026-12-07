import { Api, type ApprovalDto, type HolidayRequestDto } from './api'
import type { Account, Approval, HolidayRequest, RequestStatus } from '../types'

// Empty baseUrl: the Vite proxy forwards /api to the backend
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

export function toHolidayRequest(dto: HolidayRequestDto): HolidayRequest {
    return {
        ...dto,
        account: dto.account as Account,
        status: dto.status as RequestStatus,
        comment: dto.comment ?? null,
        decisionComment: dto.decisionComment ?? null,
        cancellationStatus: (dto.cancellationStatus ?? null) as HolidayRequest['cancellationStatus'],
        cancellationReason: dto.cancellationReason ?? null,
        // "10:00:00" → "10:00"
        fromTime: dto.fromTime ? dto.fromTime.slice(0, 5) : null,
        toTime: dto.toTime ? dto.toTime.slice(0, 5) : null,
    }
}

export function toApproval(dto: ApprovalDto): Approval {
    return {
        ...dto,
        account: dto.account as Account,
        status: dto.status as RequestStatus,
        comment: dto.comment ?? null,
        decidedAt: dto.decidedAt ?? null,
        decisionComment: dto.decisionComment ?? null,
        fromTime: dto.fromTime ? dto.fromTime.slice(0, 5) : null,
        toTime: dto.toTime ? dto.toTime.slice(0, 5) : null,
    }
}

// Our rules send { errors: [...] }, ASP.NET validation sends { errors: { Field: [...] } }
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