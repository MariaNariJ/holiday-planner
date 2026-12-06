import { api } from './client'
import { toLedgerMonth, type Ledger } from '../utils/ledger'

// Without userId: your own ledger. With userId: that employee's (accounting and system owner).
export async function loadLedger(upTo: string, userId?: string): Promise<Ledger> {
    const res = userId
        ? await api.api.balanceGetLedgerForUser(userId, { to: upTo })
        : await api.api.balanceGetMyLedger({ to: upTo })

    return {
        upTo: res.data.upTo ?? upTo,
        weeks1To5: (res.data.weeks1To5 ?? []).map(toLedgerMonth),
        week6: (res.data.week6 ?? []).map(toLedgerMonth),
    }
}