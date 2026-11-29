import { expect, type Page } from '@playwright/test'

// Password from the terminal, never in git
const password = process.env.E2E_PASSWORD ?? ''

// Log in and wait for the start page
export async function login(page: Page, email: string) {
    await page.goto('/login')
    await page.getByLabel('Email').fill(email)
    await page.getByLabel('Password').fill(password)
    await page.getByRole('button', { name: /sign in/i }).click()
    await expect(page).not.toHaveURL(/\/login/)
}

export async function logout(page: Page) {
    await page.getByRole('button', { name: 'Sign out' }).click()
    await expect(page).toHaveURL(/\/login/)
}

// A Tuesday 100+ days ahead, random week so runs don't collide
export function futureTuesday(): string {
    const d = new Date()
    d.setDate(d.getDate() + 100 + 7 * Math.floor(Math.random() * 30))
    // Skip Dec and Jan (Christmas, New Year)
    while (d.getDay() !== 2 || d.getMonth() === 11 || d.getMonth() === 0) {
        d.setDate(d.getDate() + 1)
    }
    const month = String(d.getMonth() + 1).padStart(2, '0')
    const day = String(d.getDate()).padStart(2, '0')
    return `${d.getFullYear()}-${month}-${day}`
}