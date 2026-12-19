import { act, screen, within } from '@testing-library/react'
import userEvent from '@testing-library/user-event'
import { beforeEach, describe, expect, it, vi } from 'vitest'
import type { GameSnapshot, QuestionView } from '../api/game'
import type { LobbyState } from '../api/rooms'
import type { GameConnection } from '../realtime/gameHub'
import { saveSession } from '../realtime/roomSession'
import { FakeConnection, joined } from '../test/fakeConnection'
import { renderApp } from '../test/render'

// Her bağlantı (ilk açılış, "Yeniden bağlan") yeni bir sahte bağlantı; sonuncusu `connection`.
let connections: FakeConnection[]
let connection: FakeConnection
let nextJoin: () => unknown

vi.mock('../realtime/gameHub', async (importOriginal) => ({
  ...(await importOriginal<typeof import('../realtime/gameHub')>()),
  createGameConnection: (): GameConnection => {
    connection = new FakeConnection()
    connection.invoke.mockImplementation((method) => Promise.resolve(method === 'JoinRoom' ? nextJoin() : undefined))
    connections.push(connection)
    return connection as unknown as GameConnection
  },
}))

const code = 'K7Q2M4'
const ayse = { id: 'p-1', nickname: 'Ayşe', connected: true }
const can = { id: 'p-2', nickname: 'Can', connected: true }
const playing = (players = [ayse, can]): LobbyState => ({
  code,
  packTitle: 'Bilim',
  phase: 'question',
  maxPlayers: 10,
  players,
})

function question(): QuestionView {
  const now = Date.now()
  return {
    index: 3,
    total: 10,
    category: 'Uzay',
    text: 'Hangi gezegenin bir günü, bir yılından uzundur?',
    choices: ['Merkür', 'Venüs', 'Mars'],
    startedAt: new Date(now - 8_000).toISOString(),
    endsAt: new Date(now + 12_000).toISOString(),
    serverTime: new Date(now).toISOString(),
  }
}

const midQuestion = (myChoice: number | null): GameSnapshot => ({
  phase: 'question',
  question: question(),
  answeredIds: myChoice === null ? [] : ['p-1'],
  myChoice,
  reveal: null,
  scoreboard: null,
  myScore: 2450,
})

describe('Yeniden bağlanma', () => {
  beforeEach(() => {
    localStorage.clear()
    connections = []
    nextJoin = () => joined(playing())
  })

  it('oyuncu sayfayı yenileyince aynı soruya, kendi cevabına ve puanına döner', async () => {
    saveSession({ role: 'player', code, token: 'player-token', playerId: 'p-1', nickname: 'Ayşe' })
    nextJoin = () => joined(playing(), midQuestion(1))

    renderApp(`/oda/${code}`)

    expect(await screen.findByText('Soru 4/10')).toBeInTheDocument()
    expect(screen.getByRole('timer')).toHaveTextContent('12 sn')
    expect(screen.getByText('Cevabın alındı.')).toBeInTheDocument()
    expect(screen.getByRole('button', { name: 'Venüs' })).toHaveClass('tasvir--secili')
    expect(screen.getByRole('button', { name: 'Merkür' })).toBeDisabled()
    expect(screen.getByText('2450 puan')).toBeInTheDocument()
    expect(connection.invoke).toHaveBeenCalledWith('JoinRoom', code, 'player-token')
  })

  it('henüz cevaplamadıysa şıklar açık gelir', async () => {
    saveSession({ role: 'player', code, token: 'player-token', playerId: 'p-1', nickname: 'Ayşe' })
    nextJoin = () => joined(playing(), midQuestion(null))

    renderApp(`/oda/${code}`)

    expect(await screen.findByRole('button', { name: 'Venüs' })).toBeEnabled()
    await userEvent.click(screen.getByRole('button', { name: 'Venüs' }))
    expect(connection.invoke).toHaveBeenLastCalledWith('SubmitAnswer', 3, 1)
  })

  it('host yenileyince kimin cevapladığını görür, kopan oyuncu soluk', async () => {
    saveSession({ role: 'host', code, token: 'host-token' })
    nextJoin = () => joined(playing([ayse, { ...can, connected: false }]), midQuestion(null))

    renderApp(`/oda/${code}/host`)

    expect(await screen.findByRole('heading', { name: question().text })).toBeInTheDocument()
    const players = screen.getByRole('list', { name: 'Oyuncular: 0/2 cevapladı' })
    expect(within(players).getByText('Can').parentElement).toHaveClass('oyuncu--kopuk')
    expect(within(players).getByText('(bağlantı koptu)')).toBeInTheDocument()
    expect(within(players).getByText('Ayşe').parentElement).not.toHaveClass('oyuncu--kopuk')
  })

  it('bağlantı koparsa haber verir, geri gelince odaya yeniden tanıtır ve güncel aşamayı alır', async () => {
    saveSession({ role: 'player', code, token: 'player-token', playerId: 'p-1', nickname: 'Ayşe' })
    renderApp(`/oda/${code}`)
    await screen.findByText('Sıradaki soru bekleniyor…')

    act(() => connection.reconnecting())
    expect(screen.getByRole('status')).toHaveTextContent('Bağlantı koptu, yeniden bağlanıyor…')

    // Koptuğu sırada yeni soru başlamış: yeniden bağlanınca anlık görüntüyle gelir.
    nextJoin = () => joined(playing(), midQuestion(null))
    await act(async () => connection.reconnected())

    expect(connection.invoke).toHaveBeenCalledTimes(2)
    expect(screen.queryByText('Bağlantı koptu, yeniden bağlanıyor…')).not.toBeInTheDocument()
    expect(screen.getByText('Soru 4/10')).toBeInTheDocument()
  })

  it('denemeler biterse "Yeniden bağlan" ile yeni bir bağlantı kurar', async () => {
    saveSession({ role: 'host', code, token: 'host-token' })
    renderApp(`/oda/${code}/host`)
    await screen.findByText('Sıradaki aşama bekleniyor…')

    act(() => connection.closed())
    expect(screen.getByText('Bağlantı kesildi.')).toBeInTheDocument()

    await userEvent.click(screen.getByRole('button', { name: 'Yeniden bağlan' }))

    expect(connections).toHaveLength(2)
    expect(connections[0].stop).toHaveBeenCalled()
    expect(await screen.findByText('Sıradaki aşama bekleniyor…')).toBeInTheDocument()
    expect(screen.queryByText('Bağlantı kesildi.')).not.toBeInTheDocument()
  })
})
