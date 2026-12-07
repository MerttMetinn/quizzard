import { screen, within } from '@testing-library/react'
import userEvent from '@testing-library/user-event'
import { beforeEach, describe, expect, it, vi } from 'vitest'
import type { PackSummary } from '../api/packs'
import { jsonResponse, renderApp } from '../test/render'

const packs: PackSummary[] = [
  {
    id: 'p-1',
    title: 'Karışık',
    description: 'Her konudan biraz.',
    questionCount: 8,
    createdAt: '2026-12-07T10:00:00Z',
  },
  {
    id: 'p-2',
    title: 'Doksanlar',
    description: null,
    questionCount: 12,
    createdAt: '2026-12-07T11:00:00Z',
  },
]

describe('PacksPage', () => {
  const fetchMock = vi.fn<typeof fetch>()

  beforeEach(() => {
    fetchMock.mockReset()
    vi.stubGlobal('fetch', fetchMock)
  })

  it('paketleri başlık, açıklama ve soru sayısıyla listeler', async () => {
    fetchMock.mockResolvedValueOnce(jsonResponse(packs))

    renderApp('/packs')

    const list = await screen.findByRole('list', { name: 'Paketler' })
    const cards = within(list).getAllByRole('article')
    expect(cards).toHaveLength(2)
    expect(within(cards[0]).getByRole('heading', { name: 'Karışık' })).toBeInTheDocument()
    expect(within(cards[0]).getByText('Her konudan biraz.')).toBeInTheDocument()
    expect(within(cards[0]).getByText('8 soru')).toBeInTheDocument()
    expect(within(cards[1]).getByText('12 soru')).toBeInTheDocument()
    expect(within(cards[0]).getByRole('link', { name: 'Karışık paketini düzenle' })).toHaveAttribute(
      'href',
      '/packs/p-1/edit',
    )
    expect(screen.getByRole('link', { name: '+ Yeni paket' })).toHaveAttribute('href', '/packs/new')
    expect(fetchMock).toHaveBeenCalledWith('/api/packs', undefined)
  })

  it('hiç paket yoksa boş durumu gösterir', async () => {
    fetchMock.mockResolvedValueOnce(jsonResponse([]))

    renderApp('/packs')

    expect(await screen.findByText('Henüz hiç paket yok.')).toBeInTheDocument()
    expect(screen.queryByRole('list', { name: 'Paketler' })).not.toBeInTheDocument()
  })

  it('hata olursa mesaj gösterir ve "Tekrar dene" ile yeniden yükler', async () => {
    fetchMock.mockResolvedValueOnce(jsonResponse({}, 500)).mockResolvedValueOnce(jsonResponse(packs))

    renderApp('/packs')

    const alert = await screen.findByRole('alert')
    expect(alert).toHaveTextContent('Paketler yüklenemedi')

    await userEvent.click(within(alert).getByRole('button', { name: 'Tekrar dene' }))

    expect(await screen.findByRole('heading', { name: 'Doksanlar' })).toBeInTheDocument()
    expect(screen.queryByRole('alert')).not.toBeInTheDocument()
  })
})
