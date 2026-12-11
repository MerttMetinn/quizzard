import { useMutation } from '@tanstack/react-query'
import { useNavigate } from 'react-router'
import { createRoom } from '../api/rooms'
import { saveSession } from '../realtime/roomSession'
import { Button } from './ui/Button'

interface HostRoomButtonProps {
  packId: string
  packTitle: string
}

/** Paketle oda açar, host kimliğini bu cihazda saklar ve büyük ekran lobisine geçer. */
export function HostRoomButton({ packId, packTitle }: HostRoomButtonProps) {
  const navigate = useNavigate()
  const create = useMutation({
    mutationFn: () => createRoom(packId),
    onSuccess: (room) => {
      saveSession({ role: 'host', code: room.code, token: room.hostToken })
      void navigate(`/oda/${room.code}/host`)
    },
  })

  return (
    <>
      <Button
        onClick={() => create.mutate()}
        disabled={create.isPending}
        aria-label={`${packTitle} paketiyle oda aç`}
      >
        {create.isPending ? 'Oda açılıyor…' : 'Oda aç'}
      </Button>
      {create.isError && (
        <p className="field-error" role="alert">
          Oda açılamadı. Biraz sonra tekrar dene.
        </p>
      )}
    </>
  )
}
