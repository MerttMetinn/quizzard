import { useState } from 'react'
import { Link, Navigate, useNavigate, useParams } from 'react-router'
import { ConnectionNotice } from '../components/ConnectionNotice'
import { PlayerLayout } from '../components/PlayerLayout'
import { buttonClass } from '../components/ui/buttonClass'
import { clearSession, loadSession } from '../realtime/roomSession'
import { useRoom, type GameView } from '../realtime/useRoom'
import { useSound } from '../sound/useSound'
import { PlayerGame } from './PlayerGame'

/** Telefonda lobi (kim geldi, host başlatana kadar bekle) ve oyun başlayınca cevap ekranı. */
export function PlayerLobbyPage() {
  const { code = '' } = useParams()
  const navigate = useNavigate()
  const [playerSession] = useState(() => loadSession(code, 'player'))

  const { play } = useSound()

  function handleGameEvent(view: GameView) {
    if (view.phase === 'reveal') {
      const mine = view.reveal.results.find((r) => r.playerId === playerSession?.playerId)
      play(mine?.correct ? 'dogru' : 'yanlis')
    } else if (view.phase === 'scoreboard' && view.scoreboard.isFinal) {
      play('tur-sonu')
    }
  }

  const { lobby, game, score, status, error, reconnect, answer } = useRoom(playerSession, {
    onGameEvent: handleGameEvent,
    onKicked: () => {
      clearSession(code, 'player')
      void navigate(`/katil/${code}`, {
        replace: true,
        state: { notice: 'Host seni lobiden çıkardı.' },
      })
    },
  })

  if (!playerSession) {
    return <Navigate to={`/katil/${code}`} replace />
  }

  const notice = <ConnectionNotice status={status} onReconnect={reconnect} />

  if (status !== 'error' && lobby && lobby.phase !== 'lobby') {
    return (
      <>
        {notice}
        <PlayerGame
          game={game}
          playerId={playerSession.playerId}
          nickname={playerSession.nickname}
          score={score}
          onAnswer={async (questionIndex, choiceIndex) => {
            play('secim')
            await answer(questionIndex, choiceIndex)
          }}
        />
      </>
    )
  }

  return (
    <>
      {notice}
      <PlayerLayout
        name={playerSession.nickname}
        stage={
          <>
            <div className="sayac">
              <span>{lobby?.packTitle ?? 'Lobi'}</span>
              <span>Oda {playerSession.code}</span>
            </div>
            <h1 className="soru__metin" aria-live="polite">
              {status === 'error' ? 'Lobiye bağlanılamadı.' : 'Host oyunu başlatana kadar bekle.'}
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
    </>
  )
}
