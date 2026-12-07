import type { PackSummary } from '../api/packs'

interface PackCardProps {
  pack: PackSummary
}

export function PackCard({ pack }: PackCardProps) {
  return (
    <article className="card pack-card" aria-labelledby={`pack-${pack.id}`}>
      <h2 id={`pack-${pack.id}`} className="pack-card__title">
        {pack.title}
      </h2>
      {pack.description && <p className="pack-card__description muted">{pack.description}</p>}
      <p className="badge">{pack.questionCount} soru</p>
    </article>
  )
}
