import type { ReactNode } from 'react'
import { Stage } from './ui/Stage'

interface PlayerLayoutProps {
  /** Oyuncunun takma adı. */
  name: string
  /** Sağ üstte duran durum bilgisi (puan, süre). */
  status?: ReactNode
  /** Perdenin üstü: soru numarası, kısa soru metni. */
  stage: ReactNode
  /** Eylemler (şıklar); başparmağın uzandığı alt bölgede durur. */
  children: ReactNode
}

/**
 * Telefon düzeni: telefon da küçük bir perdedir. Tek elle oynanır; soru üstte,
 * dokunulan her şey ekranın alt yarısında (başparmak bölgesi).
 */
export function PlayerLayout({ name, status, stage, children }: PlayerLayoutProps) {
  return (
    <div className="oyuncu-ekran">
      <header className="oyuncu-ekran__ust">
        <span className="oyuncu-ekran__ad">{name}</span>
        {status}
      </header>
      <Stage as="main" thin className="oyuncu-ekran__perde">
        <div>{stage}</div>
        <div className="oyuncu-ekran__eylem">{children}</div>
      </Stage>
    </div>
  )
}
