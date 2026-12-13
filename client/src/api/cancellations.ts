import { api } from './client'
import type { CancellationRequestDto } from './api'
import type { Account, CancellationRequest } from '../types'

function toCancellation(dto: CancellationRequestDto): CancellationRequest {
    return {
        id: dto.id ?? '',
        holidayRequestId: dto.holidayRequestId ?? '',
        employeeName: dto.employeeName ?? '',
        account: dto.account as Account,
        fromDate: dto.fromDate ?? '',
        toDate: dto.toDate ?? '',
        hours: dto.hours ?? 0,
        status: dto.status as CancellationRequest['status'],
        createdAt: dto.createdAt ?? '',
        decidedAt: dto.decidedAt ?? null,
        decisionComment: dto.decisionComment ?? null,
    }
}

export async function loadPendingCancellations(): Promise<CancellationRequest[]> {
    const res = await api.api.cancellationRequestsGet({ status: 'pending' })
    return res.data.map(toCancellation)
}

export async function loadHandledCancellations(): Promise<CancellationRequest[]> {
    const res = await api.api.cancellationRequestsGet({ status: 'handled' })
    return res.data.map(toCancellation)
}

export async function approveCancellation(id: string): Promise<void> {
    await api.api.cancellationRequestsApprove(id)
}

export async function denyCancellation(id: string, reason?: string): Promise<void> {
    await api.api.cancellationRequestsDeny(id, { comment: reason })
}

// Employee asks accounting to cancel approved holiday
export async function requestCancellation(holidayId: string): Promise<void> {
    await api.api.holidayRequestsRequestCancellation(holidayId)
}