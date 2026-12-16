import { expect, test } from '@playwright/test'

// Password from the terminal, never in git
const password = process.env.E2E_PASSWORD ?? ''

test('an employee can log in and see My holiday', async ({ page }) => {
    await page.goto('/login')

    await page.getByLabel('Email').fill('employee@businessesbjerg.com')
    await page.getByLabel('Password').fill(password)
    await page.getByRole('button', { name: /sign in|log in/i }).click()

    // Landed on My holiday
    await expect(page.getByRole('heading', { name: 'My holiday' })).toBeVisible()
})