import { expect, test } from '@playwright/test'
import { login } from './helpers'

test('employee sees the team calendar with own row first', async ({ page }) => {
    await login(page, 'employee@businessesbjerg.com')

    // Open from the sidebar
    await page.getByRole('link', { name: 'Team calendar' }).click()

    await expect(page.getByRole('heading', { name: 'Team calendar' })).toBeVisible()
    // Own row is marked
    await expect(page.getByRole('rowheader', { name: /\(you\)/ })).toBeVisible()
})

test('accounting sees the calendar without an own row', async ({ page }) => {
    await login(page, 'accounting@businessesbjerg.com')

    await page.getByRole('link', { name: 'Team calendar' }).click()

    await expect(page.getByRole('heading', { name: 'Team calendar' })).toBeVisible()
    await expect(page.getByRole('rowheader', { name: /\(you\)/ })).toHaveCount(0)
})