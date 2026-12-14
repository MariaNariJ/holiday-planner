import { api } from './client'
import type { TransferRequestDto } from './api'
import type { Account, RequestStatus } from '../types'

// Server always sends all fields
export type TransferRequest = Omit<Required<TransferRequestDto>, 'account' | 'status'> & {
    account: Account
    status: RequestStatus
}

// Server sends plain text errors
async function readTextError(e: unknown): Promise<never> {
    if (e instanceof Response && !e.bodyUsed) {
        const text = await e.text()
        if (text) throw { error: text.replace(/^"|"$/g, '') }
    }
    throw e
}

export async function loadMyTransfers() {
    const res = await api.api.transferRequestsMine()
    return res.data as TransferRequest[]
}

export async function requestTransfer(account: Account, hours: number) {
    const res = await api.api.transferRequestsCreate({ account, hours }).catch(readTextError)
    return res.data as TransferRequest
}

export async function loadPendingTransfers() {
    const res = await api.api.transferRequestsList({ status: 'pending' })
    return res.data as TransferRequest[]
}

export async function loadHandledTransfers() {
    const res = await api.api.transferRequestsList({ status: 'handled' })
    return res.data as TransferRequest[]
}
export async function approveTransfer(id: string) {
    await api.api.transferRequestsApprove(id).catch(readTextError)
}

export async function denyTransfer(id: string, comment?: string) {
    await api.api.transferRequestsDeny(id, { comment }).catch(readTextError)
}   