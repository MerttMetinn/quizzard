import type { ReactNode } from 'react'
import { Stage } from './ui/Stage'

export interface HostPlayer {
  id: string
  name: string
  answered: boolean
}

interface HostLayoutProps {
  /** Oda/paket adı; perdenin üstünde, çerçevede durur. */
  title: string
  roomCode: string
  players: HostPlayer[]
  children: ReactNode
}

/**
 * Büyük ekran (TV) düzeni: perde ekranı kaplar, tüm ölçüler ekran boyutuna göre büyür
 * (2-4 metreden okunmak için). Oyuncular perdenin altında özdeş tasvirler olarak sıralanır;
 * kimin cevapladığı tek tek değil, sıra taranarak okunur.
 */
export function HostLayout({ title, roomCode, players, children }: HostLayoutProps) {
  const answered = players.filter((p) => p.answered).length
  return (
    <div className="host">
      <header className="host__ust">
        <p className="host__baslik">{title}</p>
        <p className="host__kod">
          Oda kodu <strong>{roomCode}</strong>
        </p>
      </header>
      <Stage as="main" lightUp className="host__perde">
        {children}
      </Stage>
      <footer>
        <ul className="host__oyuncular" aria-label={`Oyuncular: ${answered}/${players.length} cevapladı`}>
          {players.map((player) => (
            <li key={player.id} className={player.answered ? 'oyuncu oyuncu--cevapladi' : 'oyuncu'}>
              <span className="oyuncu__tasvir" aria-hidden="true" />
              {player.name}
              {player.answered && <span className="sr-only"> (cevapladı)</span>}
            </li>
          ))}
        </ul>
      </footer>
    </div>
  )
}
