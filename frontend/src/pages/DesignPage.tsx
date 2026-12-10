import { useState } from 'react'
import { Link } from 'react-router'
import { ChoicePlates, type PlateState } from '../components/ChoicePlates'
import { ConfirmDialog } from '../components/ConfirmDialog'
import { HostLayout, type HostPlayer } from '../components/HostLayout'
import { PlayerLayout } from '../components/PlayerLayout'
import { Badge } from '../components/ui/Badge'
import { Button } from '../components/ui/Button'
import { buttonClass } from '../components/ui/buttonClass'
import { Field } from '../components/ui/Field'
import { CloseIcon, PlusIcon } from '../components/ui/Icon'
import { Stage } from '../components/ui/Stage'

// Vitrindeki her şey örnek veridir; gerçek oda/oyuncu bilgisi değildir.
const sample = {
  pack: 'Bilim',
  roomCode: 'K7Q2M4',
  question: 'Hangi gezegenin bir günü, bir yılından uzundur?',
  choices: ['Merkür', 'Venüs', 'Mars', 'Neptün'],
  players: [
    { id: '1', name: 'Ayşe', answered: true },
    { id: '2', name: 'Can', answered: true },
    { id: '3', name: 'Deniz', answered: false },
    { id: '4', name: 'Ece', answered: true },
    { id: '5', name: 'Mert', answered: false },
    { id: '6', name: 'Selin', answered: false },
  ] satisfies HostPlayer[],
}

const swatches = [
  ['--oda', 'Oda'],
  ['--cerceve', 'Çerçeve'],
  ['--perde', 'Perde'],
  ['--murekkep', 'Mürekkep'],
  ['--isik', 'Işık'],
  ['--kizil', 'Kızıl'],
  ['--civit', 'Çivit'],
  ['--yaprak', 'Yaprak'],
  ['--safran', 'Safran'],
] as const

const demoStates: PlateState[] = ['idle', 'selected', 'correct', 'wrong']

/** Tasarım sisteminin canlı vitrini: token'lar, bileşenler ve iki düzen (örnek veriyle). */
export function DesignPage() {
  const [dialogOpen, setDialogOpen] = useState(false)
  const [name, setName] = useState('')

  return (
    <div className="vitrin">
      <header className="page-header">
        <h1>Tasarım sistemi</h1>
        <p className="muted">Karagöz perdesi: karanlık oda, ışıklı perde, perdeye bastırılan tasvirler.</p>
      </header>

      <section aria-labelledby="renkler">
        <h2 id="renkler">Renkler</h2>
        <ul className="vitrin__renkler">
          {swatches.map(([token, label]) => (
            <li key={token} className="vitrin__renk">
              <span style={{ background: `var(${token})` }} />
              <span>
                {label} <code>{token}</code>
              </span>
            </li>
          ))}
        </ul>
      </section>

      <section aria-labelledby="butonlar">
        <h2 id="butonlar">Butonlar ve rozetler</h2>
        <div className="vitrin__satir">
          <Button>Başla</Button>
          <Button variant="ikincil">
            <PlusIcon className="simge" />
            Soru ekle
          </Button>
          <Button variant="tehlike">Paketi sil</Button>
          <Button disabled>Bekleniyor</Button>
          <Badge tone="oda">12 soru</Badge>
        </div>
      </section>

      <section aria-labelledby="perde-ornek">
        <h2 id="perde-ornek">Perde, form alanı ve tasvirler</h2>
        <Stage>
          <h3 className="soru__metin">{sample.question}</h3>
          <ChoicePlates choices={sample.choices} stateOf={(i) => demoStates[i]} label="Tasvir durumları" />
          <p className="soru__kategori">Kategori: Uzay</p>
        </Stage>
        <Stage thin>
          <Field id="vitrin-ad" label="Takma ad" error={name.length > 12 ? 'En fazla 12 karakter.' : undefined}>
            {(props) => <input {...props} value={name} placeholder="Büyücü adın" onChange={(e) => setName(e.target.value)} />}
          </Field>
          <div className="vitrin__satir">
            <Button variant="simge" aria-label="Temizle" onClick={() => setName('')}>
              <CloseIcon className="simge" />
            </Button>
            <Button variant="ikincil" onClick={() => setDialogOpen(true)}>
              Diyaloğu aç
            </Button>
          </div>
        </Stage>
      </section>

      <section aria-labelledby="duzenler">
        <h2 id="duzenler">Düzenler</h2>
        <p className="muted">Her biri kendi ekranında, gerçek boyutunda açılır.</p>
        <div className="vitrin__satir">
          <Link to="/tasarim/host" className={buttonClass('birincil')}>
            Host (TV) düzeni
          </Link>
          <Link to="/tasarim/oyuncu" className={buttonClass('ikincil')}>
            Oyuncu (telefon) düzeni
          </Link>
        </div>
      </section>

      {dialogOpen && (
        <ConfirmDialog
          title="Oda kapatılsın mı?"
          message="Herkes odadan çıkarılacak. Bu işlem geri alınamaz."
          confirmLabel="Evet, kapat"
          cancelLabel="Vazgeç"
          onConfirm={() => setDialogOpen(false)}
          onCancel={() => setDialogOpen(false)}
        />
      )}
    </div>
  )
}

export function HostPreviewPage() {
  return (
    <HostLayout title={sample.pack} roomCode={sample.roomCode} players={sample.players}>
      <div className="host__sayac">
        <span>Soru 4/10</span>
        <span className="sayi">14 sn</span>
      </div>
      <h1 className="host__soru">{sample.question}</h1>
      <ChoicePlates choices={sample.choices} className="host__tasvirler" label="Şıklar" />
    </HostLayout>
  )
}

export function PlayerPreviewPage() {
  const [selected, setSelected] = useState<number | null>(null)
  return (
    <PlayerLayout
      name="Ayşe"
      status={<Badge tone="oda">1240 puan</Badge>}
      stage={
        <>
          <div className="sayac">
            <span>Soru 4/10</span>
            <span className="sayi">14 sn</span>
          </div>
          <h1>{sample.question}</h1>
        </>
      }
    >
      <ChoicePlates
        choices={sample.choices}
        className="tasvirler--oda"
        label="Şıklar"
        disabled={selected !== null}
        stateOf={(i) => (selected === null ? 'idle' : i === selected ? 'selected' : 'dimmed')}
        onSelect={setSelected}
      />
    </PlayerLayout>
  )
}
