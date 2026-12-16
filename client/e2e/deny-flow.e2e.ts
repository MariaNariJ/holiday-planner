import { expect, test } from '@playwright/test'
import { formatDateRange } from '../src/utils/format'
import { futureTuesday, login, logout } from './helpers'

test('accounting denies a request and the employee sees the reason', async ({ page }) => {
    const date = futureTuesday()
    const dateText = formatDateRange(date, date)
    // Unique texts, so we find our own row
    const comment = `E2E comment ${Date.now()}`
    const reason = `E2E reason ${Date.now()}`

    // Employee sends a request
    await login(page, 'employee@businessesbjerg.com')
    await page.getByRole('button', { name: '+ New request' }).click()
    await page.getByLabel('Holiday type').selectOption('weeks_1_5')
    await page.getByLabel('First day').fill(date)
    await page.getByLabel('Last day').fill(date)
    await page.getByLabel('Comment (optional)').fill(comment)
    await page.getByRole('button', { name: 'Send request' }).click()
    await expect(page.getByRole('row').filter({ hasText: dateText })).toContainText('Pending')
    await logout(page)

    // Accounting sees the comment and denies
    await login(page, 'accounting@businessesbjerg.com')
    const row = page.getByRole('row').filter({ hasText: 'Emma' }).filter({ hasText: dateText })
    await row.getByRole('button', { name: /details/i }).click()
    await expect(page.getByText(comment)).toBeVisible()
    await row.getByRole('button', { name: 'Deny' }).click()
    await page.getByRole('textbox').fill(reason)
    await page.getByRole('button', { name: 'Deny request' }).click()
    await expect(row).toHaveCount(0)
    await logout(page)

    // Employee sees the reason
    await login(page, 'employee@businessesbjerg.com')
    await page.getByRole('button', { name: 'Denied' }).click()
    const deniedRow = page.getByRole('row').filter({ hasText: dateText })
    await deniedRow.getByRole('button', { name: /details/i }).click()
    await expect(page.getByText('Reason for denying')).toBeVisible()
    await expect(page.getByText(reason)).toBeVisible()
})