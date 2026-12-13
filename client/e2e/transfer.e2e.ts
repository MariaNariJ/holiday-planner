import { expect, test } from '@playwright/test'
import { login } from './helpers'

test('an employee sees the server message when a transfer is refused', async ({ page }) => {
    await login(page, 'employee@test.dk')

    // Open the card
    const card = page.locator('details', { hasText: 'Transfer holiday to next year' })
    await card.getByText('Transfer holiday to next year').click()

    // Far too many hours, so nothing is saved
    await card.getByLabel('Hours').fill('9999')
    await card.getByRole('button', { name: 'Request transfer' }).click()

    // The server's own text, not the general one
    const alert = card.getByRole('alert')
    await expect(alert).toContainText(/not turned on|more hours than you have/)
    await expect(alert).not.toContainText('Could not send the request')
})

test('accounting can filter the requests page to transfers', async ({ page }) => {
    await login(page, 'accounting@test.dk')

    await page.getByRole('link', { name: 'Requests' }).click()
    await page.getByRole('button', { name: /Transfers/ }).click()

    // The transfer list or its empty text
    await expect(page.getByText(/Would expire|No transfer requests are waiting/).first()).toBeVisible()
})