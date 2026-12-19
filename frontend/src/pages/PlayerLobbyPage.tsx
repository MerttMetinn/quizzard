import { useState } from 'react'
import { Link, Navigate, useNavigate, useParams } from 'react-router'
import { PlayerLayout } from '../components/PlayerLayout'
import { buttonClass } from '../components/ui/buttonClass'
import { clearSession, loadSession } from '../realtime/roomSession'
import { useLobby } from '../realtime/useLobby'

/** Telefonda lobi: kim geldi, host başlatana kadar bekle. */
export function PlayerLobbyPage() {
  const { code = '' } = useParams()
  const navigate = useNavigate()
  const [playerSession] = useState(() => loadSession(code, 'player'))

  const { lobby, status, error } = useLobby(playerSession, {
    onKicked: () => {
      clearSession(code, 'player')
      void navigate(`/katil/${code}`, { replace: true, state: { notice: 'Host seni lobiden çıkardı.' } })
    },
  })

  if (!playerSession) {
    return <Navigate to={`/katil/${code}`} replace />
  }

  const started = lobby !== null && lobby.phase !== 'lobby'

  return (
    <PlayerLayout
      name={playerSession.nickname}
      stage={
        <>
          <div className="sayac">
            <span>{lobby?.packTitle ?? 'Lobi'}</span>
            <span>Oda {playerSession.code}</span>
          </div>
          <h1 className="soru__metin" aria-live="polite">
            {status === 'error'
              ? 'Lobiye bağlanılamadı.'
              : started
                ? 'Oyun başladı!'
                : 'Host oyunu başlatana kadar bekle.'}
          </h1>
        </>
      }
    >
      {status === 'error' ? (
        <div className="oyuncu-lobi">
          <p>{error}</p>
          <Link to={`/katil/${code}`} className={buttonClass('birincil')}>
            Tekrar katıl
          </Link>
        </div>
      ) : (
        lobby && (
          <div className="oyuncu-lobi">
            <h2 className="oyuncu-lobi__baslik">
              Lobide {lobby.players.length}/{lobby.maxPlayers} kişi
            </h2>
            <ul className="oyuncu-lobi__liste">
              {lobby.players.map((p) => (
                <li key={p.id} className={p.id === playerSession.playerId ? 'oyuncu-lobi__ben' : undefined}>
                  {p.nickname}
                  {p.id === playerSession.playerId && <span className="oyuncu-lobi__sen"> (sen)</span>}
                </li>
              ))}
            </ul>
          </div>
        )
      )}
    </PlayerLayout>
  )
}
