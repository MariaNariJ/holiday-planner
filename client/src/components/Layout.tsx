import { isAuthenticated, getUserRole } from '../utils/auth'
import { NavLink, Navigate, Outlet, useNavigate } from 'react-router-dom'

export default function Layout() {
    const navigate = useNavigate()
    const isAccounting = getUserRole() === 'accounting'

    // Pages inside the layout need login; send everyone else to the login page.
    if (!isAuthenticated()) {
        return <Navigate to="/login" replace />
    }

    function handleLogout() {
        sessionStorage.removeItem('token')
        navigate('/login', { replace: true })
    }

    return (
        <>
            <header className="topbar">
                <span className="brand">Business Esbjerg</span>
                <nav aria-label="Main menu">
                    <NavLink to="/my-holiday">My holiday</NavLink>
                    {/* Only accounting sees the Approvals link */}
                    {isAccounting && <NavLink to="/approvals">Approvals</NavLink>}
                    <button type="button" onClick={handleLogout}>
                        Sign out
                    </button>
                </nav>
            </header>

            <main className="content">
                <Outlet />
            </main>
        </>
    )
}