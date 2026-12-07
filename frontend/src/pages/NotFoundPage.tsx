import { Link } from 'react-router'

export function NotFoundPage() {
  return (
    <section className="empty-state">
      <p className="empty-state__icon" aria-hidden="true">
        🌫️
      </p>
      <h1>Bu sayfa bir sis büyüsüyle kaybolmuş</h1>
      <p className="muted">Aradığın adres yok ya da taşınmış.</p>
      <Link to="/" className="button-link">
        Ana sayfaya dön
      </Link>
    </section>
  )
}
