import { act, screen, within } from '@testing-library/react'
import userEvent from '@testing-library/user-event'
import { afterEach, beforeEach, describe, expect, it, vi } from 'vitest'
import type { QuestionView, RevealView, ScoreboardView } from '../api/game'
import type { LobbyState } from '../api/rooms'
import type { GameConnection } from '../realtime/gameHub'
import { saveSession } from '../realtime/roomSession'
import { FakeConnection, joined } from '../test/fakeConnection'
import { jsonResponse, renderApp } from '../test/render'

let connection: FakeConnection

vi.mock('../realtime/gameHub', async (importOriginal) => ({
  ...(await importOriginal<typeof import('../realtime/gameHub')>()),
  createGameConnection: (): GameConnection => connection as unknown as GameConnection,
}))

const code = 'K7Q2M4'
const ayse = { id: 'p-1', nickname: 'Ayşe', connected: true }
const can = { id: 'p-2', nickname: 'Can', connected: true }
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
    { playerId: 'p-1', nickname: 'Ayşe', score: 875, rank: 1, previousRank: 1 },
    { playerId: 'p-2', nickname: 'Can', score: 0, rank: 2, previousRank: 1 },
  ],
})

describe('Oyun ekranları', () => {
  beforeEach(() => {
    localStorage.clear()
    connection = new FakeConnection()
    connection.invoke.mockImplementation((method) => Promise.resolve(method === 'JoinRoom' ? joined(playing) : undefined))
  })

  afterEach(() => {
    vi.useRealTimers()
    vi.unstubAllGlobals()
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
      expect(screen.getByText('1. sıradasın')).toBeInTheDocument()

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
          ? Promise.resolve(joined(playing))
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
  describe('skor ve podyum', () => {
    const names = ['Ayşe', 'Can', 'Deniz', 'Ece', 'Mert', 'Selin', 'Tuna']
    const standings = names.map((nickname, i) => ({
      playerId: `p-${i + 1}`,
      nickname,
      score: 1000 - i * 100,
      rank: i + 1,
      // Can bu soruda 4.'lükten 2.'liğe çıktı.
      previousRank: nickname === 'Can' ? 4 : i + 1,
    }))
    const board = (isFinal: boolean): ScoreboardView => ({ afterQuestion: 0, total: 2, isFinal, standings })

    it('host ara skorda ilk 5i gösterir, sıra atlayanı vurgular', async () => {
      saveSession({ role: 'host', code, token: 'host-token' })
      renderApp(`/oda/${code}/host`)
      await screen.findByText('Sıradaki aşama bekleniyor…')

      connection.emit('ScoreboardShown', board(false))

      const rows = within(screen.getByRole('list', { name: 'Sıralama' })).getAllByRole('listitem')
      expect(rows).toHaveLength(5)
      expect(rows[1]).toHaveClass('skor__satir--yukselen')
      expect(within(rows[1]).getByLabelText('2 sıra yükseldi')).toBeInTheDocument()
      expect(rows[0]).not.toHaveClass('skor__satir--yukselen')
      expect(screen.getByText('ve 2 oyuncu daha')).toBeInTheDocument()
    })

    it('host oyun sonunda podyumu ve tüm sıralamayı gösterir, seçilen paketle yeni tur açar', async () => {
      const fetchMock = vi.fn<typeof fetch>().mockResolvedValue(
        jsonResponse([{ id: 'pack-2', title: 'Tarih', description: null, questionCount: 8, createdAt: '' }]),
      )
      vi.stubGlobal('fetch', fetchMock)
      saveSession({ role: 'host', code, token: 'host-token' })
      renderApp(`/oda/${code}/host`)
      await screen.findByText('Sıradaki aşama bekleniyor…')

      connection.emit('ScoreboardShown', board(true))

      expect(screen.getByRole('heading', { name: 'Oyun bitti!' })).toBeInTheDocument()
      const podium = within(screen.getByRole('list', { name: 'Podyum' })).getAllByRole('listitem')
      expect(podium.map((li) => li.textContent)).toEqual([
        'Ayşe1000 puanDerece: 1',
        'Can900 puanDerece: 2',
        'Deniz800 puanDerece: 3',
      ])
      expect(within(screen.getByRole('list', { name: 'Tüm sıralama' })).getAllByRole('listitem')).toHaveLength(4)

      await screen.findByRole('option', { name: 'Tarih' })
      await userEvent.selectOptions(screen.getByLabelText('Sıradaki tur'), 'Tarih')
      await userEvent.click(screen.getByRole('button', { name: 'Tekrar oyna' }))
      expect(connection.invoke).toHaveBeenLastCalledWith('PlayAgain', 'pack-2')

      // Sunucu odayı lobiye döndürür: aynı oyuncular, yeni paket, "Başlat" yeniden.
      connection.emit('LobbyUpdated', { ...playing, phase: 'lobby', packTitle: 'Tarih' })
      expect(await screen.findByRole('button', { name: 'Başlat' })).toBeEnabled()
      expect(screen.getByText('Tarih')).toBeInTheDocument()
    })

    it('host aynı paketle tekrar oynayabilir', async () => {
      vi.stubGlobal('fetch', vi.fn<typeof fetch>().mockResolvedValue(jsonResponse([])))
      saveSession({ role: 'host', code, token: 'host-token' })
      renderApp(`/oda/${code}/host`)
      await screen.findByText('Sıradaki aşama bekleniyor…')
      connection.emit('ScoreboardShown', board(true))

      await userEvent.click(screen.getByRole('button', { name: 'Tekrar oyna' }))

      expect(connection.invoke).toHaveBeenLastCalledWith('PlayAgain', null)
    })

    it('oyuncu kendi sırasını ve yükselişini görür; yeni turda lobiye sıfır puanla döner', async () => {
      saveSession({ role: 'player', code, token: 'player-token', playerId: 'p-2', nickname: 'Can' })
      renderApp(`/oda/${code}`)
      await screen.findByText('Sıradaki soru bekleniyor…')

      connection.emit('ScoreboardShown', board(false))
      expect(screen.getByText('2. sıradasın')).toBeInTheDocument()
      expect(screen.getByText('▲ 2 sıra yükseldin!')).toBeInTheDocument()
      expect(within(screen.getByRole('list', { name: 'İlk beş' })).getAllByRole('listitem')).toHaveLength(5)
      expect(screen.getByText('900 puan')).toBeInTheDocument()

      connection.emit('ScoreboardShown', board(true))
      expect(screen.getByText('2. oldun')).toBeInTheDocument()
      expect(within(screen.getByRole('list', { name: 'Podyum' })).getAllByRole('listitem')).toHaveLength(3)

      connection.emit('LobbyUpdated', { ...playing, phase: 'lobby' })
      expect(screen.getByRole('heading', { name: 'Host oyunu başlatana kadar bekle.' })).toBeInTheDocument()

      connection.emit('LobbyUpdated', playing)
      connection.emit('QuestionStarted', question())
      expect(screen.getByText('0 puan')).toBeInTheDocument()
    })
  })
})
