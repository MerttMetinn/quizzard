import type { ReactNode } from 'react'
import { Stage } from './ui/Stage'

export interface HostPlayer {
  id: string
  name: string
  answered: boolean
  /** false: bağlantısı koptu (telefon kilitlendi, sayfa kapandı); tasviri soluk görünür, puanı durur. */
  connected?: boolean
}

interface HostLayoutProps {
  /** Paket adı; çerçevenin üst kenarına yazılır. */
  title: string
  roomCode: string
  players: HostPlayer[]
  /** Oyuncu sırasının ekran okuyucu etiketi; verilmezse "X/Y cevapladı". */
  playersLabel?: string
  /** Verilirse her kukla bir düğmedir (lobide oyuncuyu çıkarmak için). */
  onPlayerClick?: (player: HostPlayer) => void
  children: ReactNode
}

/**
 * Büyük ekran (TV) düzeni: ahşap çerçeve ekranı kaplar, perde onun içinde. Tüm ölçüler ekran
 * boyutuna göre büyür (2-4 metreden okunmak için). Oyuncular, çerçevenin alt kenarından perdeye
 * uzanan sopalı tasvirlerdir; cevaplayanın tasviri perdeye kalkar ve ışık alır. Kimin cevapladığı
 * tek tek değil, sıra taranarak okunur.
 */
export function HostLayout({ title, roomCode, players, playersLabel, onPlayerClick, children }: HostLayoutProps) {
  const answered = players.filter((p) => p.answered).length
  return (
    <div className="host">
      <div className="host__cerceve">
        <header className="host__ust">
          <p className="host__baslik">{title}</p>
          <p className="host__madalyon">
            <span className="sr-only">Oda kodu </span>
            <strong>{roomCode}</strong>
          </p>
        </header>
        <Stage as="main" lightUp className="host__perde">
          {children}
        </Stage>
        <ul
          className="host__oyuncular"
          aria-label={playersLabel ?? `Oyuncular: ${answered}/${players.length} cevapladı`}
        >
          {players.map((player) => (
            <li
              key={player.id}
              className={[
                'oyuncu',
                player.answered && 'oyuncu--cevapladi',
                player.connected === false && 'oyuncu--kopuk',
              ]
                .filter(Boolean)
                .join(' ')}
            >
              {onPlayerClick ? (
                <button
                  type="button"
                  className="oyuncu__dugme"
                  aria-label={`${player.name} adlı oyuncuyu çıkar`}
                  onClick={() => onPlayerClick(player)}
                >
                  <span className="oyuncu__tasvir" aria-hidden="true" />
                  <span className="oyuncu__ad">{player.name}</span>
                </button>
              ) : (
                <>
                  <span className="oyuncu__tasvir" aria-hidden="true" />
                  <span className="oyuncu__ad">
                    {player.name}
                    {player.answered && <span className="sr-only"> (cevapladı)</span>}
                    {player.connected === false && <span className="sr-only"> (bağlantı koptu)</span>}
                  </span>
                </>
              )}
            </li>
          ))}
        </ul>
      </div>
    </div>
  )
}
