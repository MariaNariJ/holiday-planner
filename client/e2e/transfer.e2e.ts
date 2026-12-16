import { expect, test } from '@playwright/test'
import { login } from './helpers'

test('an employee cannot request a transfer when transfers are disabled', async ({ page }) => {
    await login(page, 'employee@businessesbjerg.com')

    const card = page.locator('details', { hasText: 'Transfer holiday to next year' })
    await card.getByText('Transfer holiday to next year').click()

    await expect(card.getByText('Transfers of unused holiday are currently disabled.')).toBeVisible()

    await card.getByLabel('Hours').fill('9999')
    await expect(card.getByRole('button', { name: 'Request transfer' })).toBeDisabled()
})

test('accounting can filter the requests page to transfers', async ({ page }) => {
    await login(page, 'accounting@businessesbjerg.com')

    await page.getByRole('link', { name: 'Requests' }).click()
    await page.getByRole('button', { name: /Transfers/ }).click()

    // The transfer list or its empty text
    await expect(page.getByText(/Would expire|No transfer requests are waiting/).first()).toBeVisible()
})