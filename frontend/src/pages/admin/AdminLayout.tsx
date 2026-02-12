import { Link, Outlet, useLocation } from 'react-router-dom';

export function AdminLayout() {
  const location = useLocation();

  return (
    <div className="admin-container">
      <header className="admin-header">
        <Link to="/admin" className="admin-logo">
          <h1>Stepwise Admin</h1>
        </Link>
        <nav className="admin-nav">
          <Link
            to="/admin"
            className={`admin-nav-link ${location.pathname === '/admin' ? 'active' : ''}`}
          >
            Dashboard
          </Link>
          <Link
            to="/admin/slidesets/new"
            className={`admin-nav-link ${location.pathname === '/admin/slidesets/new' ? 'active' : ''}`}
          >
            + New SlideSet
          </Link>
          <Link
            to="/admin/sessions/new"
            className={`admin-nav-link ${location.pathname === '/admin/sessions/new' ? 'active' : ''}`}
          >
            + New Session
          </Link>
        </nav>
        <Link to="/" className="admin-nav-link legacy-link">
          Legacy Mode
        </Link>
      </header>
      <main className="admin-main">
        <Outlet />
      </main>
    </div>
  );
}
