import { Link } from 'react-router'
import type { PackSummary } from '../api/packs'
import { Badge } from './ui/Badge'
import { buttonClass } from './ui/buttonClass'
import { Stage } from './ui/Stage'

interface PackCardProps {
  pack: PackSummary
}

export function PackCard({ pack }: PackCardProps) {
  return (
    <Stage as="article" thin className="pack-card" aria-labelledby={`pack-${pack.id}`}>
      <h2 id={`pack-${pack.id}`} className="pack-card__title">
        {pack.title}
      </h2>
      {pack.description && <p className="pack-card__description muted">{pack.description}</p>}
      <div className="pack-card__footer">
        <Badge>{pack.questionCount} soru</Badge>
        <Link to={`/packs/${pack.id}/edit`} className="pack-card__link" aria-label={`${pack.title} paketini düzenle`}>
          Düzenle
        </Link>
      </div>
      <Link
        to={`/packs/${pack.id}/play`}
        className={buttonClass('birincil')}
        aria-label={`${pack.title} paketiyle tek başına oyna`}
      >
        Tek başına oyna
      </Link>
    </Stage>
  )
}
