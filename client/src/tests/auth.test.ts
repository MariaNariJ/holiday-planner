import { beforeEach, describe, expect, test } from 'bun:test'
import { getUserName, getUserRole, homePath, isAuthenticated, mustChangePassword } from '../utils/auth'


// Bun has no sessionStorage, so we fake it with a Map
const store = new Map<string, string>()
globalThis.sessionStorage = {
    getItem: (key: string) => store.get(key) ?? null,
    setItem: (key: string, value: string) => void store.set(key, value),
    removeItem: (key: string) => void store.delete(key),
    clear: () => store.clear(),
    key: () => null,
    length: 0,
}

// Builds a fake JWT; the signature is not checked in the frontend, so any text works
function makeToken(claims: Record<string, unknown>) {
    const encode = (obj: object) => Buffer.from(JSON.stringify(obj)).toString('base64url')
    return `${encode({ alg: 'HS256', typ: 'JWT' })}.${encode(claims)}.signature`
}

// One hour from now, in seconds like a real JWT
const inOneHour = Math.floor(Date.now() / 1000) + 3600

// Start every test logged out
beforeEach(() => store.clear())

describe('isAuthenticated', () => {
    test('is false when there is no token', () => {
        expect(isAuthenticated()).toBe(false)
    })

    test('is true for a token that has not expired', () => {
        store.set('token', makeToken({ role: 'employee', exp: inOneHour }))
        expect(isAuthenticated()).toBe(true)
    })

    test('is false and removes the token when it has expired', () => {
        store.set('token', makeToken({ role: 'employee', exp: 1 }))
        expect(isAuthenticated()).toBe(false)
        expect(store.has('token')).toBe(false)
    })

    test('is false for a broken token', () => {
        store.set('token', 'not-a-jwt')
        expect(isAuthenticated()).toBe(false)
    })
})

describe('getUserRole', () => {
    test('returns the role from the token', () => {
        store.set('token', makeToken({ role: 'accounting', exp: inOneHour }))
        expect(getUserRole()).toBe('accounting')
    })

    test('returns null when logged out', () => {
        expect(getUserRole()).toBeNull()
    })
})

describe('getUserName', () => {
    // Regression test: atob alone turned ø into strange characters
    test('keeps Danish letters in the name', () => {
        store.set('token', makeToken({ name: 'Søren Sørensen', exp: inOneHour }))
        expect(getUserName()).toBe('Søren Sørensen')
    })

    test('falls back to email when the token has no name', () => {
        store.set('token', makeToken({ email: 'employee@test.dk', exp: inOneHour }))
        expect(getUserName()).toBe('employee@test.dk')
    })
})

describe('homePath', () => {
    test('each role has its own start page', () => {
        expect(homePath('employee')).toBe('/my-holiday')
        expect(homePath('accounting')).toBe('/approvals')
        expect(homePath('system_owner')).toBe('/employees')
    })

    test('an unknown or missing role goes to login', () => {
        expect(homePath(null)).toBe('/login')
        expect(homePath('admin')).toBe('/login')
    })
})

describe('mustChangePassword', () => {
    test('is true when the token has the marker', () => {
        store.set('token', makeToken({ role: 'employee', must_change_password: 'true', exp: inOneHour }))
        expect(mustChangePassword()).toBe(true)
    })

    test('is false for a normal token', () => {
        store.set('token', makeToken({ role: 'employee', exp: inOneHour }))
        expect(mustChangePassword()).toBe(false)
    })

    test('is false when logged out', () => {
        expect(mustChangePassword()).toBe(false)
    })

    test('homePath sends the user to choose a password first', () => {
        store.set('token', makeToken({ role: 'employee', must_change_password: 'true', exp: inOneHour }))
        expect(homePath('employee')).toBe('/change-password')
    })
})