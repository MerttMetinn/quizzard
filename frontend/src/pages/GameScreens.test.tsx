import { act, screen, within } from '@testing-library/react'
import userEvent from '@testing-library/user-event'
import { afterEach, beforeEach, describe, expect, it, vi } from 'vitest'
import type { QuestionView, RevealView, ScoreboardView } from '../api/game'
import type { LobbyState } from '../api/rooms'
import type { GameConnection } from '../realtime/gameHub'
import { saveSession } from '../realtime/roomSession'
import { FakeConnection } from '../test/fakeConnection'
import { renderApp } from '../test/render'

let connection: FakeConnection

vi.mock('../realtime/gameHub', async (importOriginal) => ({
  ...(await importOriginal<typeof import('../realtime/gameHub')>()),
  createGameConnection: (): GameConnection => connection as unknown as GameConnection,
}))

const code = 'K7Q2M4'
const ayse = { id: 'p-1', nickname: 'Ayşe' }
const can = { id: 'p-2', nickname: 'Can' }
const playing: LobbyState = { code, packTitle: 'Bilim', phase: 'question', maxPlayers: 10, players: [ayse, can] }

/** Sunucunun saati bu cihazınkinden bir saat GERİ: geri sayım yine de sunucuya göre doğru olmalı. */
function question(index = 0, serverClockOffsetMs = -60 * 60 * 1000): QuestionView {
  const server = Date.now() + serverClockOffsetMs
  return {
    index,
    total: 2,
    category: 'Uzay',
    text: 'Hangi gezegenin bir günü, bir yılından uzundur?',
    choices: ['Merkür', 'Venüs', 'Mars'],
    startedAt: new Date(server).toISOString(),
    endsAt: new Date(server + 20_000).toISOString(),
    serverTime: new Date(server).toISOString(),
  }
}

const reveal: RevealView = {
  index: 0,
  correctIndex: 1,
  distribution: [1, 1, 0],
  results: [
    { playerId: 'p-1', choice: 1, correct: true, points: 875, score: 875 },
    { playerId: 'p-2', choice: 0, correct: false, points: 0, score: 0 },
  ],
}

const scoreboard = (isFinal: boolean): ScoreboardView => ({
  afterQuestion: isFinal ? 1 : 0,
  total: 2,
  isFinal,
  standings: [
    { playerId: 'p-1', nickname: 'Ayşe', score: 875, rank: 1 },
    { playerId: 'p-2', nickname: 'Can', score: 0, rank: 2 },
  ],
})

describe('Oyun ekranları', () => {
  beforeEach(() => {
    localStorage.clear()
    connection = new FakeConnection()
    connection.invoke.mockImplementation((method) => Promise.resolve(method === 'JoinRoom' ? playing : undefined))
  })

  afterEach(() => {
    vi.useRealTimers()
  })

  describe('host (TV)', () => {
    beforeEach(() => saveSession({ role: 'host', code, token: 'host-token' }))

    it('soruyu, sunucu saatine göre geri sayımı ve kaç kişinin cevapladığını gösterir', async () => {
      vi.useFakeTimers({ toFake: ['Date', 'setInterval', 'clearInterval'] })
      renderApp(`/oda/${code}/host`)
      await screen.findByText('Sıradaki aşama bekleniyor…')

      connection.emit('QuestionStarted', question())

      expect(screen.getByRole('heading', { name: question().text })).toBeInTheDocument()
      expect(screen.getByRole('timer')).toHaveTextContent('20 sn')
      expect(screen.getByText('0/2 cevapladı')).toBeInTheDocument()

      act(() => vi.advanceTimersByTime(5_000))
      expect(screen.getByRole('timer')).toHaveTextContent('15 sn')

      connection.emit('AnswerProgress', { questionIndex: 0, playerId: 'p-1', answered: 1, players: 2 })
      expect(screen.getByText('1/2 cevapladı')).toBeInTheDocument()
      const players = screen.getByRole('list', { name: 'Oyuncular: 1/2 cevapladı' })
      expect(within(players).getByText('Ayşe').parentElement).toHaveClass('oyuncu--cevapladi')
      expect(within(players).getByText('Can').parentElement).not.toHaveClass('oyuncu--cevapladi')
    })

    it('host akışı yönetir: cevabı gösterir (doğru şık + dağılım), skorlar, oyun sonu', async () => {
      renderApp(`/oda/${code}/host`)
      await screen.findByText('Sıradaki aşama bekleniyor…')
      connection.emit('QuestionStarted', question())

      await userEvent.click(screen.getByRole('button', { name: 'Cevabı göster' }))
      expect(connection.invoke).toHaveBeenLastCalledWith('NextStep')

      connection.emit('QuestionRevealed', reveal)
      expect(screen.getByText('Doğru cevap: B')).toBeInTheDocument()
      const plates = screen.getByRole('list', { name: 'Şıklar ve kaç kişinin seçtiği' })
      expect(within(plates).getByRole('button', { name: /Venüs/ })).toHaveClass('tasvir--dogru')
      expect(within(plates).getByRole('button', { name: /Venüs/ })).toHaveTextContent('1 kişi')
      expect(within(plates).getByRole('button', { name: /Mars/ })).toHaveTextContent('0 kişi')
      expect(screen.queryByRole('timer')).not.toBeInTheDocument()

      await userEvent.click(screen.getByRole('button', { name: 'Skorlar' }))
      connection.emit('ScoreboardShown', scoreboard(false))
      const standings = screen.getByRole('list', { name: 'Sıralama' })
      expect(within(standings).getAllByRole('listitem').map((li) => li.textContent)).toEqual([
        '1.Ayşe875 puan',
        '2.Can0 puan',
      ])

      await userEvent.click(screen.getByRole('button', { name: 'Sonraki soru' }))
      connection.emit('ScoreboardShown', scoreboard(true))
      expect(screen.getByRole('heading', { name: 'Oyun bitti!' })).toBeInTheDocument()
      expect(screen.queryByRole('button', { name: 'Sonraki soru' })).not.toBeInTheDocument()
    })
  })

  describe('oyuncu (telefon)', () => {
    beforeEach(() => saveSession({ role: 'player', code, token: 'player-token', playerId: 'p-1', nickname: 'Ayşe' }))

    it('büyük şıkla cevaplar, "cevabın alındı" görür, sonra doğru/yanlış ve puanı', async () => {
      renderApp(`/oda/${code}`)
      await screen.findByText('Sıradaki soru bekleniyor…')
      connection.emit('QuestionStarted', question())

      expect(screen.getByRole('timer')).toHaveTextContent('20 sn')
      await userEvent.click(screen.getByRole('button', { name: 'Venüs' }))

      expect(connection.invoke).toHaveBeenLastCalledWith('SubmitAnswer', 0, 1)
      expect(await screen.findByText('Cevabın alındı.')).toBeInTheDocument()
      expect(screen.getByRole('button', { name: 'Merkür' })).toBeDisabled()

      connection.emit('QuestionRevealed', reveal)
      expect(screen.getByText('Doğru!')).toBeInTheDocument()
      expect(screen.getByText('+875 puan')).toBeInTheDocument()
      expect(screen.getByText('875 puan')).toBeInTheDocument()
      expect(screen.getByRole('button', { name: 'Venüs' })).toHaveClass('tasvir--dogru')

      connection.emit('ScoreboardShown', scoreboard(false))
      expect(screen.getByText('2 kişi içinde 1. sıradasın · 875 puan')).toBeInTheDocument()

      // Yeni soru: seçim sıfırlanır, şıklar yeniden açılır.
      connection.emit('QuestionStarted', question(1))
      expect(screen.getByRole('button', { name: 'Venüs' })).toBeEnabled()
    })

    it('yanlış cevapta kendi şıkkını ve doğrusunu gösterir', async () => {
      saveSession({ role: 'player', code, token: 'player-token', playerId: 'p-2', nickname: 'Can' })
      renderApp(`/oda/${code}`)
      await screen.findByText('Sıradaki soru bekleniyor…')
      connection.emit('QuestionStarted', question())
      await userEvent.click(screen.getByRole('button', { name: 'Merkür' }))

      connection.emit('QuestionRevealed', reveal)

      expect(screen.getByText('Yanlış!')).toBeInTheDocument()
      expect(screen.getByText('Bu sefer puan yok.')).toBeInTheDocument()
      expect(screen.getByRole('button', { name: 'Merkür' })).toHaveClass('tasvir--yanlis')
      expect(screen.getByRole('button', { name: 'Venüs' })).toHaveClass('tasvir--dogru')
    })

    it('sunucu reddederse nedenini gösterir', async () => {
      connection.invoke.mockImplementation((method) =>
        method === 'JoinRoom'
          ? Promise.resolve(playing)
          : Promise.reject(new Error("An unexpected error occurred invoking 'SubmitAnswer'. HubException: Süre doldu.")),
      )
      renderApp(`/oda/${code}`)
      await screen.findByText('Sıradaki soru bekleniyor…')
      connection.emit('QuestionStarted', question())

      await userEvent.click(screen.getByRole('button', { name: 'Mars' }))

      expect(await screen.findByRole('alert')).toHaveTextContent('Süre doldu.')
      expect(screen.queryByText('Cevabın alındı.')).not.toBeInTheDocument()
    })
  })
})
