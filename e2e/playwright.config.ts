import { defineConfig, devices } from '@playwright/test'

/**
 * Uçtan uca testler çalışan bir Quizzard'a karşı koşar; sistemi kendileri başlatmaz.
 *  - CI: docker compose (web: http://localhost:8080), kısa soru süresiyle.
 *  - Yerelde: `npm run dev` + API için E2E_BASE_URL=http://localhost:5173
 */
export default defineConfig({
  testDir: './tests',
  // Tek oyun birkaç tarayıcı bağlamında uzun sürer; aynı anda tek test yeter.
  workers: 1,
  fullyParallel: false,
  forbidOnly: !!process.env.CI,
  retries: 0,
  timeout: 3 * 60_000,
  expect: { timeout: 15_000 },
  reporter: process.env.CI ? [['list'], ['html', { open: 'never' }]] : [['list']],
  use: {
    baseURL: process.env.E2E_BASE_URL ?? 'http://localhost:8080',
    locale: 'tr-TR',
    // Başarısız testte adım adım iz (trace) ve video saklanır; CI bunları artefakt olarak yükler.
    trace: 'retain-on-failure',
    video: 'retain-on-failure',
    screenshot: 'only-on-failure',
  },
  projects: [{ name: 'chromium', use: { ...devices['Desktop Chrome'] } }],
})
