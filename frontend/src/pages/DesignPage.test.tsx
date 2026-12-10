import { screen, within } from '@testing-library/react'
import userEvent from '@testing-library/user-event'
import { describe, expect, it } from 'vitest'
import { renderApp } from '../test/render'

describe('Tasarım vitrini', () => {
  it('host düzeninde oda kodunu, soruyu ve kimlerin cevapladığını gösterir', () => {
    renderApp('/tasarim/host')

    expect(screen.getByText('K7Q2M4')).toBeInTheDocument()
    expect(screen.getByRole('heading', { level: 1 })).toHaveTextContent('Hangi gezegenin')
    const players = screen.getByRole('list', { name: 'Oyuncular: 3/6 cevapladı' })
    expect(within(players).getAllByRole('listitem')).toHaveLength(6)
    // Host ekranı uygulama menüsü olmadan, tam ekran açılır.
    expect(screen.queryByRole('navigation', { name: 'Ana menü' })).not.toBeInTheDocument()
  })

  it('oyuncu düzeninde şık seçilince diğer şıklar kilitlenir', async () => {
    renderApp('/tasarim/oyuncu')

    const choices = screen.getByRole('list', { name: 'Şıklar' })
    await userEvent.click(within(choices).getByRole('button', { name: /Venüs/ }))

    for (const button of within(choices).getAllByRole('button')) {
      expect(button).toBeDisabled()
    }
  })

  it('diyalog Escape ile kapanır ve güvenli seçenek odakta başlar', async () => {
    renderApp('/tasarim')

    await userEvent.click(screen.getByRole('button', { name: 'Diyaloğu aç' }))
    const dialog = screen.getByRole('alertdialog', { name: 'Oda kapatılsın mı?' })
    expect(within(dialog).getByRole('button', { name: 'Vazgeç' })).toHaveFocus()

    await userEvent.keyboard('{Escape}')
    expect(screen.queryByRole('alertdialog')).not.toBeInTheDocument()
  })
})
