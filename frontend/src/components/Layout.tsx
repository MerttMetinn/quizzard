import { Link, NavLink, Outlet } from 'react-router'

export function Layout() {
  return (
    <div className="shell">
      <header className="topbar">
        <Link to="/" className="brand">
          Quizzard <span aria-hidden="true">🧙</span>
        </Link>
        <nav aria-label="Ana menü" className="nav">
          <NavLink to="/" end>
            Oyna
          </NavLink>
          <NavLink to="/packs">Paketler</NavLink>
        </nav>
      </header>
      <main className="page">
        <Outlet />
      </main>
    </div>
  )
}
