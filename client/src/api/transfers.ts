import { api } from './client'
import type { TransferRequestDto } from './api'

export type TransferRequest = TransferRequestDto
export async function loadMyTransfers() {
    const res = await api.api.transferRequestsMine()
    return res.data
}

export async function requestTransfer(account: string, hours: number) {
    await api.api.transferRequestsCreate({ account, hours })
}

export async function loadPendingTransfers() {
    const res = await api.api.transferRequestsList({ status: 'pending' })
    return res.data
}

export async function approveTransfer(id: string) {
    await api.api.transferRequestsApprove(id)
}

export async function denyTransfer(id: string, comment: string) {
    await api.api.transferRequestsDeny(id, { comment })
}   