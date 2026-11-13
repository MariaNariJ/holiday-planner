import { Api, type HolidayRequestDto } from './api'
import type { Account, HolidayRequest, RequestStatus } from '../types'

// Empty baseUrl so calls go to /api/... and the Vite proxy forwards them to the backend.

export const api = new Api({
    baseUrl: '',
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