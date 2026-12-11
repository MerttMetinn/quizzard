import { Link, NavLink, Outlet } from 'react-router'
import { useSound } from '../sound/useSound'
import { MarkIcon, SoundOffIcon, SoundOnIcon } from './ui/Icon'

export function Layout() {
  const { enabled, setEnabled } = useSound()

  return (
    <div className="shell">
      <header className="topbar">
        <Link to="/" className="brand">
          <MarkIcon className="brand__isaret" />
          Quizzard
        </Link>
        <nav aria-label="Ana menü" className="nav">
          <NavLink to="/" end>
            Oyna
          </NavLink>
          <NavLink to="/packs">Paketler</NavLink>
          <NavLink to="/katil">Katıl</NavLink>
          <button
            type="button"
            className="ses-dugmesi"
            aria-pressed={enabled}
            aria-label="Ses efektleri"
            title={enabled ? 'Sesi kapat' : 'Sesi aç'}
            onClick={() => setEnabled(!enabled)}
          >
            {enabled ? <SoundOnIcon className="simge" /> : <SoundOffIcon className="simge" />}
          </button>
        </nav>
      </header>
      <main className="page">
        <Outlet />
      </main>
    </div>
  )
}
