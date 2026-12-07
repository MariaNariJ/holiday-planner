import { api } from './client'
import type { Liability } from '../types'

export async function loadLiability(date: string): Promise<Liability> {
    const res = await api.api.balanceGetLiability({ date })
    const dto = res.data
    return {
        date: dto.date ?? date,
        employees: (dto.employees ?? []).map((e) => ({
            userId: e.userId ?? '',
            fullName: e.fullName ?? '',
            weeks1To5Hours: e.weeks1To5Hours ?? 0,
            week6Hours: e.week6Hours ?? 0,
        })),
        totalWeeks1To5Hours: dto.totalWeeks1To5Hours ?? 0,
        totalWeek6Hours: dto.totalWeek6Hours ?? 0,
    }
}