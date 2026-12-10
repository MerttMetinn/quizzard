import { screen, within } from '@testing-library/react'
import userEvent from '@testing-library/user-event'
import { beforeEach, describe, expect, it, vi } from 'vitest'
import type { PackPlay } from '../api/packs'
import { jsonResponse, renderApp } from '../test/render'

const play: PackPlay = {
  id: 'p-1',
  title: 'Doksanlar',
  questions: [
    { id: 'q-1', category: 'Nostalji', text: 'Tamagotchi nedir?', choices: ['Sanal evcil hayvan', 'Tatlı'] },
    { id: 'q-2', category: 'Dizi', text: "Hangisi bir 90'lar dizisi?", choices: ['Bizimkiler', 'Ezel'] },
    { id: 'q-3', category: 'Müzik', text: 'Şımarık kimin şarkısı?', choices: ['Tarkan', 'Sezen Aksu'] },
  ],
}

// Sunucunun cevap anahtarı: her sorunun doğru şıkkı 0.
function answerResponse(init: RequestInit | undefined) {
  const { choiceIndex } = JSON.parse(String(init?.body)) as { choiceIndex: number }
  return jsonResponse({ correct: choiceIndex === 0, correctIndex: 0 })
}

describe('Tek başına oyun', () => {
  const fetchMock = vi.fn<typeof fetch>()

  beforeEach(() => {
    fetchMock.mockReset()
    fetchMock.mockImplementation(async (input, init) => {
      const url = String(input)
      if (url === '/api/packs/p-1/play') return jsonResponse(play)
      if (url.endsWith('/answer')) return answerResponse(init)
      throw new Error(`Beklenmeyen istek: ${url}`)
    })
    vi.stubGlobal('fetch', fetchMock)
  })

  it('paketin sorularını sırayla sorar ve sonunda sonucu gösterir', async () => {
    const user = userEvent.setup()
    renderApp('/packs/p-1/play')

    expect(await screen.findByRole('heading', { name: 'Doksanlar' })).toBeInTheDocument()
    expect(screen.getByText('Soru 1/3')).toBeInTheDocument()

    // 1: doğru, 2: doğru, 3: yanlış → 2/3, en uzun seri 2
    await user.click(screen.getByRole('button', { name: 'Sanal evcil hayvan' }))
    await user.click(await screen.findByRole('button', { name: 'Sonraki soru' }))
    expect(screen.getByText('Soru 2/3')).toBeInTheDocument()
    expect(screen.queryByText('Tamagotchi nedir?')).not.toBeInTheDocument()

    await user.click(screen.getByRole('button', { name: 'Bizimkiler' }))
    await user.click(await screen.findByRole('button', { name: 'Sonraki soru' }))
    expect(screen.getByTestId('streak')).toHaveTextContent('2')

    await user.click(screen.getByRole('button', { name: 'Sezen Aksu' }))
    expect(await screen.findByText(/Yanlış!/)).toBeInTheDocument()
    await user.click(screen.getByRole('button', { name: 'Sonucu gör' }))

    const summary = screen.getByRole('article', { name: 'Tur bitti!' })
    expect(summary).toHaveTextContent('2/3 doğru')
    expect(summary).toHaveTextContent('En uzun seri: 2')
    expect(fetchMock).toHaveBeenCalledWith(
      '/api/questions/q-3/answer',
      expect.objectContaining({ body: JSON.stringify({ choiceIndex: 1 }) }),
    )
  })

  it('"Tekrar oyna" yeni karışık turu sıfır skorla başlatır', async () => {
    const user = userEvent.setup()
    renderApp('/packs/p-1/play')

    for (const choice of ['Sanal evcil hayvan', 'Bizimkiler', 'Tarkan']) {
      await user.click(await screen.findByRole('button', { name: choice }))
      await user.click(await screen.findByRole('button', { name: /Sonraki soru|Sonucu gör/ }))
    }
    const summary = screen.getByRole('article', { name: 'Tur bitti!' })
    expect(summary).toHaveTextContent('3/3 doğru')

    await user.click(within(summary).getByRole('button', { name: 'Tekrar oyna' }))

    expect(await screen.findByText('Soru 1/3')).toBeInTheDocument()
    expect(screen.getByTestId('score')).toHaveTextContent('0')
    expect(fetchMock.mock.calls.filter(([url]) => url === '/api/packs/p-1/play')).toHaveLength(2)
  })

  it('cevap gönderilemezse uyarır ve yeniden seçtirir', async () => {
    fetchMock.mockImplementation(async (input, init) => {
      const url = String(input)
      if (url === '/api/packs/p-1/play') return jsonResponse(play)
      return fetchMock.mock.calls.filter(([u]) => String(u).endsWith('/answer')).length === 1
        ? jsonResponse({}, 500)
        : answerResponse(init)
    })
    const user = userEvent.setup()
    renderApp('/packs/p-1/play')

    await user.click(await screen.findByRole('button', { name: 'Sanal evcil hayvan' }))
    expect(await screen.findByRole('alert')).toHaveTextContent('Cevap gönderilemedi')

    await user.click(screen.getByRole('button', { name: 'Sanal evcil hayvan' }))
    expect(await screen.findByText(/Doğru!/)).toBeInTheDocument()
    expect(screen.queryByRole('alert')).not.toBeInTheDocument()
  })

  it('olmayan pakette bilgi verir', async () => {
    fetchMock.mockResolvedValue(jsonResponse({ status: 404 }, 404))

    renderApp('/packs/yok/play')

    expect(await screen.findByRole('alert')).toHaveTextContent('Bu paket bulunamadı')
    expect(screen.getByRole('link', { name: 'Paketlere dön' })).toHaveAttribute('href', '/packs')
  })

  it('paket listesinden tek başına oyuna geçilir', async () => {
    fetchMock.mockImplementation(async (input) =>
      String(input) === '/api/packs'
        ? jsonResponse([{ id: 'p-1', title: 'Doksanlar', description: null, questionCount: 3, createdAt: '2026-12-07T10:00:00Z' }])
        : jsonResponse(play),
    )
    const user = userEvent.setup()
    renderApp('/packs')

    await user.click(await screen.findByRole('link', { name: 'Doksanlar paketiyle tek başına oyna' }))

    expect(await screen.findByText('Soru 1/3')).toBeInTheDocument()
  })
})
