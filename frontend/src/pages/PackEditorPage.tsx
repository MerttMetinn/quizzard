import { useQuery, useQueryClient } from '@tanstack/react-query'
import { Link, useParams } from 'react-router'
import { ApiError } from '../api/http'
import { createPack, deletePack, fetchPack, packKeys, updatePack, type SavePackRequest } from '../api/packs'
import { PackForm } from '../components/PackForm'
import { buttonClass } from '../components/ui/buttonClass'

export function NewPackPage() {
  const queryClient = useQueryClient()

  async function save(request: SavePackRequest) {
    await createPack(request)
    // Liste önbelleği artık eski: bir sonraki görüntülemede yeniden çekilsin.
    await queryClient.invalidateQueries({ queryKey: packKeys.all })
  }

  return <PackForm onSave={save} />
}

export function EditPackPage() {
  const { id = '' } = useParams()
  const queryClient = useQueryClient()
  const { data: pack, error, isPending } = useQuery({
    queryKey: packKeys.detail(id),
    queryFn: () => fetchPack(id),
    // Düzenleme ekranı her açıldığında güncel hâli görsün; formu yarıda yenilemesin.
    staleTime: 0,
    refetchOnWindowFocus: false,
  })

  if (isPending) {
    return (
      <p className="muted" role="status">
        Paket çağrılıyor…
      </p>
    )
  }

  if (error) {
    const notFound = error instanceof ApiError && error.status === 404
    return (
      <section className="empty-state" role="alert">
        <p>{notFound ? 'Bu paket bulunamadı. Silinmiş olabilir.' : 'Büyü ters tepti! Paket yüklenemedi.'}</p>
        <Link to="/packs" className={buttonClass('birincil')}>
          Paketlere dön
        </Link>
      </section>
    )
  }

  async function save(request: SavePackRequest) {
    const saved = await updatePack(id, request)
    queryClient.setQueryData(packKeys.detail(id), saved)
    await queryClient.invalidateQueries({ queryKey: packKeys.all, exact: true })
  }

  async function remove() {
    await deletePack(id)
    queryClient.removeQueries({ queryKey: packKeys.detail(id) })
    await queryClient.invalidateQueries({ queryKey: packKeys.all, exact: true })
  }

  // key: başka bir pakete geçilirse form state'i sıfırdan kurulur (effect ile sıfırlamaya gerek kalmaz).
  return <PackForm key={pack.id} pack={pack} onSave={save} onDelete={remove} />
}
