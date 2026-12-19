import type { RoomStatus } from '../realtime/useRoom'
import { Button } from './ui/Button'

interface ConnectionNoticeProps {
  status: RoomStatus
  onReconnect: () => void
}

/**
 * Bağlantı koptuğunda ekranın üstünde duran şerit. Kendiliğinden yeniden denenirken yalnızca haber verir;
 * denemeler bittiyse (ör. uygulama uzun süre arka planda kaldı) elle yeniden bağlanma düğmesi gösterir.
 */
export function ConnectionNotice({ status, onReconnect }: ConnectionNoticeProps) {
  if (status !== 'reconnecting' && status !== 'closed') return null

  return (
    <div className="baglanti" role="status">
      {status === 'reconnecting' ? (
        <p>Bağlantı koptu, yeniden bağlanıyor…</p>
      ) : (
        <>
          <p>Bağlantı kesildi.</p>
          <Button onClick={onReconnect}>Yeniden bağlan</Button>
        </>
      )}
    </div>
  )
}
