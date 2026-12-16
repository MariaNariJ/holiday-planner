import { expect, test } from '@playwright/test'
import { login } from './helpers'

test('accounting sees the holiday liability with a total row', async ({ page }) => {
    await login(page, 'accounting@businessesbjerg.com')

    await page.getByRole('link', { name: 'Holiday liability' }).click()

    await expect(page.getByRole('heading', { name: 'Holiday liability' })).toBeVisible()
    await expect(page.getByRole('rowheader', { name: 'Whole company' })).toBeVisible()
})

test('an employee cannot open the page', async ({ page }) => {
    await login(page, 'employee@businessesbjerg.com')

    await page.goto('/liability')

    // Sent back to their own start page
    await expect(page).toHaveURL(/my-holiday/)
})