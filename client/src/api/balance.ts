import { api } from './client'
import type { AccountBalanceDto } from './api'
import type { AccountBalance, Balance } from '../types'

function toAccountBalance(dto: AccountBalanceDto | undefined): AccountBalance {
    return {
        earned: dto?.earned ?? 0,
        used: dto?.used ?? 0,
        pending: dto?.pending ?? 0,
        available: dto?.available ?? 0,
        nextExpiry: dto?.nextExpiry ?? null,
    }
}

// My balance on a date
export async function loadMyBalance(date: string): Promise<Balance> {
    const response = await api.api.balanceGetMine({ date })
    const dto = response.data
    return {
        date: dto.date ?? date,
        weeks1To5: toAccountBalance(dto.weeks1To5),
        week6: toAccountBalance(dto.week6),
    }
}