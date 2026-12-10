import type { ReactNode } from 'react'
import { Stage } from './ui/Stage'

interface PlayerLayoutProps {
  /** Oyuncunun takma adı. */
  name: string
  /** Sağ üstte duran durum bilgisi (puan). */
  status?: ReactNode
  /** Üstteki perde şeridi: sayaç satırı ve soru. */
  stage: ReactNode
  /** Eylemler (şıklar); odada, başparmağın uzandığı alt bölgede durur. */
  children: ReactNode
}

/**
 * Telefon düzeni: üstte küçük bir perde şeridi, altta oyuncunun elindeki tasvirler.
 * Tasvirler perdeden uzakta (geniş gölge) bekler; seçilen perdeye bastırılır ve yanar.
 */
export function PlayerLayout({ name, status, stage, children }: PlayerLayoutProps) {
  return (
    <div className="oyuncu-ekran">
      <header className="oyuncu-ekran__ust">
        <span className="oyuncu-ekran__ad">{name}</span>
        {status}
      </header>
      <Stage thin className="oyuncu-ekran__perde">
        {stage}
      </Stage>
      <main className="oyuncu-ekran__eylem">{children}</main>
    </div>
  )
}
