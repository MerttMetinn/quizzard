import { screen } from '@testing-library/react'
import userEvent from '@testing-library/user-event'
import { beforeEach, describe, expect, it, vi } from 'vitest'
import { jsonResponse, renderApp } from './test/render'

describe('App (sayfa yapısı)', () => {
  const fetchMock = vi.fn<typeof fetch>()

  beforeEach(() => {
    fetchMock.mockReset()
    vi.stubGlobal('fetch', fetchMock)
  })

  it('bilinmeyen adreste 404 sayfası gösterir', () => {
    renderApp('/olmayan-sayfa')

    expect(screen.getByRole('heading', { name: /kaybolmuş/ })).toBeInTheDocument()
    expect(screen.getByRole('link', { name: 'Ana sayfaya dön' })).toHaveAttribute('href', '/')
  })

  it('menüden Paketler sayfasına geçer ve aktif bağlantıyı işaretler', async () => {
    fetchMock.mockImplementation(async (input) =>
      String(input) === '/api/packs' ? jsonResponse([]) : jsonResponse({}, 500),
    )
    renderApp('/')

    const nav = screen.getByRole('navigation', { name: 'Ana menü' })
    await userEvent.click(screen.getByRole('link', { name: 'Paketler' }))

    expect(await screen.findByRole('heading', { name: 'Soru paketleri' })).toBeInTheDocument()
    expect(nav.querySelector('[aria-current="page"]')).toHaveTextContent('Paketler')
  })
})
