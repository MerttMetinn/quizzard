import { screen } from '@testing-library/react'
import userEvent from '@testing-library/user-event'
import { beforeEach, describe, expect, it, vi } from 'vitest'
import { jsonResponse, renderApp } from '../test/render'
import { playSound } from './sounds'

// Gerçek sentez yerine hangi sesin istendiğini kaydeden sahte.
vi.mock('./sounds', () => ({ playSound: vi.fn() }))

const question = {
  id: 'q-1',
  category: 'Yazılım',
  text: 'HTTP 418 durum kodunun anlamı nedir?',
  choices: ['Not Found', "I'm a teapot"],
}

describe('Ses efektleri', () => {
  const fetchMock = vi.fn<typeof fetch>()

  beforeEach(() => {
    localStorage.clear()
    vi.mocked(playSound).mockClear()
    fetchMock.mockReset()
    vi.stubGlobal('fetch', fetchMock)
  })

  function answer(correct: boolean) {
    fetchMock
      .mockResolvedValueOnce(jsonResponse(question))
      .mockResolvedValueOnce(jsonResponse({ correct, correctIndex: 1 }))
  }

  it('doğru cevapta seçim ve "büyü tuttu" sesini çalar', async () => {
    answer(true)
    renderApp()

    await userEvent.click(await screen.findByRole('button', { name: "I'm a teapot" }))
    await screen.findByText(/Doğru!/)

    expect(vi.mocked(playSound).mock.calls).toEqual([['secim'], ['dogru']])
  })

  it('yanlış cevapta "ters tepen büyü" sesini çalar', async () => {
    answer(false)
    renderApp()

    await userEvent.click(await screen.findByRole('button', { name: 'Not Found' }))
    await screen.findByText(/Yanlış!/)

    expect(playSound).toHaveBeenLastCalledWith('yanlis')
  })

  it('ses kapatılınca hiç ses çalmaz ve tercih hatırlanır', async () => {
    answer(true)
    const { unmount } = renderApp()

    const toggle = screen.getByRole('button', { name: 'Ses efektleri' })
    expect(toggle).toHaveAttribute('aria-pressed', 'true')
    await userEvent.click(toggle)
    expect(toggle).toHaveAttribute('aria-pressed', 'false')

    await userEvent.click(await screen.findByRole('button', { name: "I'm a teapot" }))
    await screen.findByText(/Doğru!/)
    expect(playSound).not.toHaveBeenCalled()

    // Sayfa yeniden açıldığında tercih korunur.
    unmount()
    fetchMock.mockResolvedValueOnce(jsonResponse(question))
    renderApp()
    expect(screen.getByRole('button', { name: 'Ses efektleri' })).toHaveAttribute('aria-pressed', 'false')
  })
})
