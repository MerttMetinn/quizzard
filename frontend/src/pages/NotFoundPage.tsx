import { Link } from 'react-router'
import { buttonClass } from '../components/ui/buttonClass'
import { EmptyStageIcon } from '../components/ui/Icon'

export function NotFoundPage() {
  return (
    <section className="empty-state">
      <EmptyStageIcon className="empty-state__simge" />
      <h1>Bu sayfa bir sis büyüsüyle kaybolmuş</h1>
      <p className="muted">Aradığın adres yok ya da taşınmış.</p>
      <Link to="/" className={buttonClass('birincil')}>
        Ana sayfaya dön
      </Link>
    </section>
  )
}
