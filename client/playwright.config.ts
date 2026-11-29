import { defineConfig, devices } from '@playwright/test'

export default defineConfig({
    // E2E tests live here
    testDir: './e2e',
    // Own file ending, so bun test skips them
    testMatch: '**/*.e2e.ts',
    use: {
        baseURL: 'http://localhost:5173',
        // Save a trace when a test fails
        trace: 'retain-on-failure',
    },
    projects: [{ name: 'chromium', use: { ...devices['Desktop Chrome'] } }],
    // Start the client if it isn't running
    webServer: {
        command: 'bun dev',
        url: 'http://localhost:5173',
        reuseExistingServer: true,
    },
})