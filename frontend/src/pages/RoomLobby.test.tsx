import { screen, within } from '@testing-library/react'
import userEvent from '@testing-library/user-event'
import { beforeEach, describe, expect, it, vi } from 'vitest'
import type { LobbyState } from '../api/rooms'
import type { GameConnection } from '../realtime/gameHub'
import { loadSession, saveSession } from '../realtime/roomSession'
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

function lobby(players: LobbyState['players'] = [], phase = 'lobby'): LobbyState {
  return { code, packTitle: 'Bilim', phase, maxPlayers: 10, players }
}

describe('Oda lobisi', () => {
  const fetchMock = vi.fn<typeof fetch>()

  beforeEach(() => {
    localStorage.clear()
    connection = new FakeConnection()
    connection.invoke.mockImplementation((method) =>
      Promise.resolve(method === 'JoinRoom' ? joined(lobby()) : undefined),
    )
    fetchMock.mockReset()
    vi.stubGlobal('fetch', fetchMock)
  })

  describe('host', () => {
    it('paketten oda açar ve büyük ekran lobisine geçer', async () => {
      fetchMock
        .mockResolvedValueOnce(
          jsonResponse([{ id: 'pack-1', title: 'Bilim', description: null, questionCount: 10, createdAt: '' }]),
        )
        .mockResolvedValueOnce(jsonResponse({ code, hostToken: 'host-token', packId: 'pack-1', packTitle: 'Bilim' }, 201))

      const { router } = renderApp('/packs')
      await userEvent.click(await screen.findByRole('button', { name: 'Bilim paketiyle oda aç' }))

      expect(await screen.findByRole('heading', { name: /Oda kodu: K 7 Q 2 M 4/ })).toBeInTheDocument()
      expect(router.state.location.pathname).toBe(`/oda/${code}/host`)
      expect(loadSession(code, 'host')).toEqual({ role: 'host', code, token: 'host-token' })
      expect(connection.invoke).toHaveBeenCalledWith('JoinRoom', code, 'host-token')
      expect(screen.getByRole('img', { name: 'Katılma linkinin QR kodu' })).toBeInTheDocument()
      expect(screen.getByText(`localhost:3000/katil/${code}`)).toBeInTheDocument()
    })

    it('katılanları canlı gösterir ve en az bir oyuncuyla başlatır', async () => {
      saveSession({ role: 'host', code, token: 'host-token' })
      renderApp(`/oda/${code}/host`)

      const start = await screen.findByRole('button', { name: 'Başlat' })
      expect(start).toBeDisabled()
      expect(screen.getByText('Oyuncular bekleniyor…')).toBeInTheDocument()

      connection.emit('LobbyUpdated', lobby([ayse, can]))

      const players = screen.getByRole('list', { name: 'Katılan oyuncular: 2/10' })
      expect(within(players).getByText('Ayşe')).toBeInTheDocument()
      expect(within(players).getByText('Can')).toBeInTheDocument()
      expect(start).toBeEnabled()

      await userEvent.click(start)
      expect(connection.invoke).toHaveBeenLastCalledWith('StartGame')

      connection.emit('LobbyUpdated', lobby([ayse, can], 'question'))
      expect(screen.queryByRole('button', { name: 'Başlat' })).not.toBeInTheDocument()
    })

    it('onay alarak bir oyuncuyu çıkarır', async () => {
      saveSession({ role: 'host', code, token: 'host-token' })
      renderApp(`/oda/${code}/host`)
      await screen.findByRole('button', { name: 'Başlat' })
      connection.emit('LobbyUpdated', lobby([ayse, can]))

      await userEvent.click(screen.getByRole('button', { name: 'Ayşe adlı oyuncuyu çıkar' }))
      const dialog = screen.getByRole('alertdialog', { name: 'Ayşe çıkarılsın mı?' })
      await userEvent.click(within(dialog).getByRole('button', { name: 'Çıkar' }))

      expect(connection.invoke).toHaveBeenLastCalledWith('KickPlayer', 'p-1')
      expect(screen.queryByRole('alertdialog')).not.toBeInTheDocument()
    })

    it('sunucunun reddettiği işlemin nedenini gösterir', async () => {
      saveSession({ role: 'host', code, token: 'host-token' })
      connection.invoke.mockImplementation((method) =>
        method === 'JoinRoom'
          ? Promise.resolve(joined(lobby([ayse])))
          : Promise.reject(new Error("An unexpected error occurred invoking 'StartGame' on the server. HubException: Oyun zaten başladı.")),
      )
      renderApp(`/oda/${code}/host`)

      await userEvent.click(await screen.findByRole('button', { name: 'Başlat' }))

      expect(await screen.findByRole('alert')).toHaveTextContent('Oyun zaten başladı.')
    })

    it('odayı bu cihazda açmayan kişiye lobiyi göstermez', () => {
      renderApp(`/oda/${code}/host`)

      expect(screen.getByRole('heading', { name: 'Bu oda bu cihazda açılmadı.' })).toBeInTheDocument()
      expect(connection.start).not.toHaveBeenCalled()
    })
  })

  describe('oyuncu', () => {
    it('QR linkinden gelince kod hazır dolu, takma adla katılır ve lobide bekler', async () => {
      fetchMock.mockResolvedValueOnce(
        jsonResponse({ playerId: 'p-1', playerToken: 'player-token', nickname: 'Ayşe', roomCode: code }, 201),
      )
      connection.invoke.mockResolvedValue(joined(lobby([ayse, can])))

      const { router } = renderApp(`/katil/${code}`)
      expect(screen.getByLabelText('Oda kodu')).toHaveValue(code)
      await userEvent.type(screen.getByLabelText('Takma ad'), 'Ayşe')
      await userEvent.click(screen.getByRole('button', { name: 'Katıl' }))

      expect(await screen.findByRole('heading', { name: 'Host oyunu başlatana kadar bekle.' })).toBeInTheDocument()
      expect(router.state.location.pathname).toBe(`/oda/${code}`)
      expect(fetchMock).toHaveBeenCalledWith(`/api/rooms/${code}/players`, expect.objectContaining({ method: 'POST' }))
      expect(connection.invoke).toHaveBeenCalledWith('JoinRoom', code, 'player-token')
      expect(screen.getByText('(sen)').parentElement).toHaveTextContent('Ayşe')
      expect(screen.getByText('Can')).toBeInTheDocument()
    })

    it('alınmış takma adda nedenini alanın altında gösterir', async () => {
      fetchMock.mockResolvedValueOnce(jsonResponse({ status: 409, title: 'Takma ad alınmış.' }, 409))

      renderApp(`/katil/${code}`)
      await userEvent.type(screen.getByLabelText('Takma ad'), 'Ayşe')
      await userEvent.click(screen.getByRole('button', { name: 'Katıl' }))

      expect(await screen.findByText('Bu odada bu takma ad alınmış.')).toBeInTheDocument()
      expect(screen.getByLabelText('Takma ad')).toHaveAttribute('aria-invalid', 'true')
    })

    it('olmayan oda kodunda kod alanını işaretler', async () => {
      fetchMock.mockResolvedValueOnce(jsonResponse({ status: 404, title: 'Oda bulunamadı.' }, 404))

      renderApp('/katil')
      await userEvent.type(screen.getByLabelText('Oda kodu'), 'zzzzzz')
      await userEvent.type(screen.getByLabelText('Takma ad'), 'Ayşe')
      await userEvent.click(screen.getByRole('button', { name: 'Katıl' }))

      expect(await screen.findByText('Bu kodla açık bir oda yok.')).toBeInTheDocument()
      expect(screen.getByLabelText('Oda kodu')).toHaveValue('ZZZZZZ')
    })

    it('host çıkarınca katılma sayfasına nedeniyle döner', async () => {
      saveSession({ role: 'player', code, token: 'player-token', playerId: 'p-1', nickname: 'Ayşe' })
      connection.invoke.mockResolvedValue(joined(lobby([ayse])))
      const { router } = renderApp(`/oda/${code}`)
      await screen.findByText('(sen)')

      connection.emit('Kicked')

      expect(await screen.findByRole('status')).toHaveTextContent('Host seni lobiden çıkardı.')
      expect(router.state.location.pathname).toBe(`/katil/${code}`)
      expect(loadSession(code, 'player')).toBeNull()
    })

    it('kimliği olmayan kişiyi katılma sayfasına yönlendirir', () => {
      const { router } = renderApp(`/oda/${code}`)

      expect(router.state.location.pathname).toBe(`/katil/${code}`)
      expect(screen.getByLabelText('Oda kodu')).toHaveValue(code)
    })
  })
})
