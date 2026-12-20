import { devices, expect, test, type Browser, type Page } from '@playwright/test'

const nicknames = ['Ayşe', 'Can', 'Deniz']

/** Her oyuncu ayrı bir tarayıcı bağlamında (ayrı localStorage, ayrı bağlantı), telefon ekranında. */
async function joinAsPlayer(browser: Browser, code: string, nickname: string): Promise<Page> {
  const context = await browser.newContext({ ...devices['Pixel 7'], locale: 'tr-TR' })
  const page = await context.newPage()
  await page.goto(`/katil/${code}`)
  await page.getByLabel('Takma ad').fill(nickname)
  await page.getByRole('button', { name: 'Katıl' }).click()
  await expect(page.getByText('Host oyunu başlatana kadar bekle.')).toBeVisible()
  return page
}

test('host ve 3 oyuncu bir oyunu baştan sona oynar', async ({ page: host, browser }) => {
  // Host: paketi seçip oda açar; oda kodu adresten okunur.
  await host.goto('/packs')
  await host.getByRole('button', { name: 'Bilim paketiyle oda aç' }).click()
  await host.waitForURL(/\/oda\/[A-Z0-9]+\/host$/)
  const code = host.url().match(/\/oda\/([A-Z0-9]+)\/host$/)![1]

  const players = []
  for (const nickname of nicknames) {
    players.push(await joinAsPlayer(browser, code, nickname))
  }
  for (const nickname of nicknames) {
    await expect(host.getByText(nickname, { exact: true })).toBeVisible()
  }

  await host.getByRole('button', { name: 'Başlat' }).click()

  const first = host.getByText(/^Soru 1\/\d+$/)
  await expect(first).toBeVisible()
  const total = Number((await first.textContent())!.split('/')[1])
  expect(total).toBeGreaterThan(1)

  for (let i = 1; i <= total; i++) {
    const isLast = i === total
    await expect(host.getByText(`Soru ${i}/${total}`, { exact: true })).toBeVisible()

    // Son soruda bir oyuncu cevap vermez: soru, sunucunun zamanlayıcısıyla kapanmalı.
    const answering = isLast ? players.slice(0, -1) : players
    for (const [p, player] of answering.entries()) {
      const choices = player.getByRole('list', { name: 'Şıklar' }).getByRole('button')
      await choices.nth((i + p) % (await choices.count())).click()
    }

    await expect(host.getByText(/^Doğru cevap: [A-D]$/)).toBeVisible()
    for (const player of answering) {
      await expect(player.getByRole('status').filter({ hasText: /^(Doğru!|Yanlış!)$/ })).toBeVisible()
    }
    if (isLast) {
      await expect(players.at(-1)!.getByText('Süre doldu.')).toBeVisible()
      await host.getByRole('button', { name: 'Sonuçlar' }).click()
    } else {
      await host.getByRole('button', { name: 'Skorlar' }).click()
      await expect(host.getByRole('list', { name: 'Sıralama' }).getByRole('listitem')).toHaveCount(3)
      await host.getByRole('button', { name: 'Sonraki soru' }).click()
    }
  }

  // Podyum: host'ta üç oyuncu da basamaklarda; telefonlarda da oyun bitti.
  await expect(host.getByRole('heading', { name: 'Oyun bitti!' })).toBeVisible()
  const podium = host.getByRole('list', { name: 'Podyum' })
  await expect(podium.getByRole('listitem')).toHaveCount(3)
  for (const nickname of nicknames) {
    await expect(podium).toContainText(nickname)
  }
  for (const player of players) {
    await expect(player.getByRole('heading', { name: 'Oyun bitti!' })).toBeVisible()
  }
})
