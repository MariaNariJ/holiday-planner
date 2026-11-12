import { Api } from './api'

// Empty baseUrl so calls go to /api/... and the Vite proxy forwards them to the backend.
export const api = new Api({ baseUrl: '' })