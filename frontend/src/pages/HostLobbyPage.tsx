import { useState, type ReactNode } from 'react'
import { Link, useParams } from 'react-router'
import type { LobbyPlayer } from '../api/rooms'
import { ConfirmDialog } from '../components/ConfirmDialog'
import { HostLayout } from '../components/HostLayout'
import { RoomQr } from '../components/RoomQr'
import { Button } from '../components/ui/Button'
import { buttonClass } from '../components/ui/buttonClass'
import { Stage } from '../components/ui/Stage'
import { loadSession } from '../realtime/roomSession'
import { useLobby } from '../realtime/useLobby'

/** Büyük ekran lobisi: oda kodu, QR, katılanlar (kuklalar) ve "Başlat". */
export function HostLobbyPage() {
  const { code = '' } = useParams()
  const [hostSession] = useState(() => loadSession(code, 'host'))
  const { lobby, status, error, kick, start } = useLobby(hostSession)
  const [toKick, setToKick] = useState<LobbyPlayer | null>(null)
  const [busy, setBusy] = useState(false)
  const [actionError, setActionError] = useState<string | null>(null)

  if (!hostSession) {
    return (
      <HostMessage title="Bu oda bu cihazda açılmadı.">
        Lobiyi yalnızca odayı açan ekran yönetebilir. Yeni bir oda açmak için bir paket seç.
      </HostMessage>
    )
  }

  if (status === 'error') {
    return <HostMessage title="Lobiye bağlanılamadı.">{error}</HostMessage>
  }

  if (!lobby) {
    return (
      <div className="oda-mesaj">
        <p className="oda-mesaj__yukleniyor">Lobi hazırlanıyor…</p>
      </div>
    )
  }

  const joinUrl = `${window.location.origin}/katil/${lobby.code}`
  const players = lobby.players.map((p) => ({ id: p.id, name: p.nickname, answered: true }))
  const started = lobby.phase !== 'lobby'

  async function run(action: () => Promise<void>) {
    setBusy(true)
    setActionError(null)
    try {
      await action()
    } catch (reason) {
      setActionError(reason instanceof Error ? reason.message : 'İşlem yapılamadı.')
    } finally {
      setBusy(false)
    }
  }

  async function confirmKick() {
    if (!toKick) return
    await run(() => kick(toKick.id))
    setToKick(null)
  }

  return (
    <HostLayout
      title={lobby.packTitle}
      roomCode={lobby.code}
      players={players}
      playersLabel={`Katılan oyuncular: ${lobby.players.length}/${lobby.maxPlayers}`}
      onPlayerClick={started ? undefined : (p) => setToKick({ id: p.id, nickname: p.name })}
    >
      {started ? (
        <div className="lobi lobi--basladi">
          <h1 className="host__soru">Oyun başladı!</h1>
          <p className="lobi__durum">Soru ekranı yakında burada.</p>
        </div>
      ) : (
        <div className="lobi">
          <div className="lobi__katil">
            <p className="lobi__yonerge">Telefonundan katıl</p>
            <h1 className="lobi__kod" aria-label={`Oda kodu: ${lobby.code.split('').join(' ')}`}>
              {lobby.code}
            </h1>
            <p className="lobi__link">{joinUrl.replace(/^https?:\/\//, '')}</p>
          </div>
          <RoomQr value={joinUrl} label="Katılma linkinin QR kodu" className="lobi__qr" />
          <div className="lobi__alt">
            <p className="lobi__durum" aria-live="polite">
              {lobby.players.length === 0
                ? 'Oyuncular bekleniyor…'
                : `${lobby.players.length}/${lobby.maxPlayers} oyuncu hazır`}
            </p>
            <Button onClick={() => void run(start)} disabled={busy || lobby.players.length === 0}>
              Başlat
            </Button>
          </div>
          {actionError && (
            <p className="lobi__hata" role="alert">
              {actionError}
            </p>
          )}
        </div>
      )}
      {toKick && (
        <ConfirmDialog
          title={`${toKick.nickname} çıkarılsın mı?`}
          message="Oyuncu lobiden çıkar; isterse yeniden katılabilir."
          confirmLabel="Çıkar"
          cancelLabel="Vazgeç"
          busy={busy}
          onConfirm={() => void confirmKick()}
          onCancel={() => setToKick(null)}
        />
      )}
    </HostLayout>
  )
}

function HostMessage({ title, children }: { title: string; children: ReactNode }) {
  return (
    <div className="oda-mesaj">
      <Stage as="main" lightUp className="oda-mesaj__perde">
        <h1>{title}</h1>
        <p>{children}</p>
        <Link to="/packs" className={buttonClass('birincil')}>
          Paketlere dön
        </Link>
      </Stage>
    </div>
  )
}
