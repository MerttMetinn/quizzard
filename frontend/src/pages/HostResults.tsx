import { useQuery } from '@tanstack/react-query'
import { useState } from 'react'
import { climb, type ScoreboardView, type Standing } from '../api/game'
import { fetchPacks, packKeys } from '../api/packs'
import { Button } from '../components/ui/Button'

/** Ara skorda TV'de gösterilen satır sayısı: 2-4 metreden okunabilsin diye kısa. */
const topCount = 5

/** Sorular arası: ilk 5, bu soruda sıra atlayanlar vurgulu. */
export function HostScoreboard({ scoreboard }: { scoreboard: ScoreboardView }) {
  const top = scoreboard.standings.slice(0, topCount)
  const rest = scoreboard.standings.length - top.length
  return (
    <div className="skor">
      <h1 className="skor__baslik">
        Skorlar · {scoreboard.afterQuestion + 1}/{scoreboard.total}
      </h1>
      <StandingList standings={top} label="Sıralama" />
      {rest > 0 && <p className="skor__diger">ve {rest} oyuncu daha</p>}
    </div>
  )
}

interface HostPodiumProps {
  scoreboard: ScoreboardView
  busy: boolean
  /** Yeni tur; paket verilmezse aynı paketle. */
  onPlayAgain: (packId: string | null) => void
}

/** Oyun sonu: ilk üç sahnenin basamaklarında, altta tüm sıralama, "Tekrar oyna". */
export function HostPodium({ scoreboard, busy, onPlayAgain }: HostPodiumProps) {
  const [packId, setPackId] = useState('')
  const { data: packs } = useQuery({ queryKey: packKeys.all, queryFn: fetchPacks })
  const podium = scoreboard.standings.slice(0, 3)

  return (
    <div className="podyum">
      <h1 className="skor__baslik">Oyun bitti!</h1>
      <ol className="podyum__basamaklar" aria-label="Podyum">
        {podium.map((s, place) => (
          // Yer (sol-orta-sağ) sıradan, basamağın yüksekliği dereceden: eşit puanlılar aynı yükseklikte durur.
          <li key={s.playerId} className={`podyum__yer podyum__yer--${place + 1} podyum__yer--d${Math.min(s.rank, 3)}`}>
            <span className="podyum__kukla" aria-hidden="true" />
            <span className="podyum__ad">{s.nickname}</span>
            <span className="podyum__puan">{s.score} puan</span>
            <span className="podyum__basamak">
              <span className="sr-only">Derece: </span>
              {s.rank}
            </span>
          </li>
        ))}
      </ol>
      {scoreboard.standings.length > 3 && (
        <StandingList standings={scoreboard.standings.slice(3)} label="Tüm sıralama" compact />
      )}
      <form
        className="podyum__tekrar"
        onSubmit={(event) => {
          event.preventDefault()
          onPlayAgain(packId || null)
        }}
      >
        <label htmlFor="tekrar-paket">Sıradaki tur</label>
        <select id="tekrar-paket" value={packId} onChange={(event) => setPackId(event.target.value)}>
          <option value="">Aynı paket</option>
          {packs?.map((p) => (
            <option key={p.id} value={p.id}>
              {p.title}
            </option>
          ))}
        </select>
        <Button type="submit" disabled={busy}>
          Tekrar oyna
        </Button>
      </form>
    </div>
  )
}

function StandingList({ standings, label, compact }: { standings: Standing[]; label: string; compact?: boolean }) {
  return (
    <ol className={compact ? 'skor__liste skor__liste--sik' : 'skor__liste'} aria-label={label}>
      {standings.map((s) => {
        const up = climb(s)
        return (
          <li key={s.playerId} className={up > 0 ? 'skor__satir--yukselen' : undefined}>
            <span className="skor__derece">{s.rank}.</span>
            <span className="skor__ad">
              {s.nickname}
              {up > 0 && (
                <span className="skor__yukselis" aria-label={`${up} sıra yükseldi`}>
                  ▲{up}
                </span>
              )}
            </span>
            <span className="skor__puan">{s.score} puan</span>
          </li>
        )
      })}
    </ol>
  )
}
