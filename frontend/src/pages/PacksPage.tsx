import { useQuery } from '@tanstack/react-query'
import { Link } from 'react-router'
import { fetchPacks, packKeys } from '../api/packs'
import { PackCard } from '../components/PackCard'

export function PacksPage() {
  // TanStack Query: yüklenme, hata, önbellek ve yeniden deneme durumlarını bizim yerimize yönetir.
  const { data: packs, isPending, isError, refetch, isFetching } = useQuery({
    queryKey: packKeys.all,
    queryFn: fetchPacks,
  })

  return (
    <section>
      <header className="page-header page-header--split">
        <div>
          <h1>Soru paketleri</h1>
          <p className="muted">Bu akşam hangi temayla oynuyoruz?</p>
        </div>
        <Link to="/packs/new" className="button-link">
          + Yeni paket
        </Link>
      </header>

      {isPending && (
        <p className="muted" role="status">
          Paketler çağrılıyor…
        </p>
      )}

      {isError && (
        <div className="error" role="alert">
          <p>Büyü ters tepti! Paketler yüklenemedi.</p>
          <button type="button" onClick={() => void refetch()} disabled={isFetching}>
            Tekrar dene
          </button>
        </div>
      )}

      {packs?.length === 0 && (
        <div className="empty-state">
          <p className="empty-state__icon" aria-hidden="true">
            📜
          </p>
          <p>Henüz hiç paket yok.</p>
        </div>
      )}

      {packs && packs.length > 0 && (
        <ul className="pack-grid" aria-label="Paketler">
          {packs.map((pack) => (
            <li key={pack.id}>
              <PackCard pack={pack} />
            </li>
          ))}
        </ul>
      )}
    </section>
  )
}
