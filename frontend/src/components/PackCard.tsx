import { Link } from 'react-router'
import type { PackSummary } from '../api/packs'
import { HostRoomButton } from './HostRoomButton'
import { Badge } from './ui/Badge'
import { buttonClass } from './ui/buttonClass'

interface PackCardProps {
  pack: PackSummary
}

/** Raftaki sönük bir perde: üzerine gelinince (ya da klavyeyle odaklanınca) yanar. */
export function PackCard({ pack }: PackCardProps) {
  return (
    <article className="pack-card" aria-labelledby={`pack-${pack.id}`}>
      <h2 id={`pack-${pack.id}`} className="pack-card__title">
        {pack.title}
      </h2>
      {pack.description && <p className="pack-card__description">{pack.description}</p>}
      <div className="pack-card__footer">
        <Badge>{pack.questionCount} soru</Badge>
        <Link to={`/packs/${pack.id}/edit`} className="pack-card__link" aria-label={`${pack.title} paketini düzenle`}>
          Düzenle
        </Link>
      </div>
      <HostRoomButton packId={pack.id} packTitle={pack.title} />
      <Link
        to={`/packs/${pack.id}/play`}
        className={buttonClass('ikincil')}
        aria-label={`${pack.title} paketiyle tek başına oyna`}
      >
        Tek başına oyna
      </Link>
    </article>
  )
}
