import { isAuthenticated } from '../utils/auth'
import { NavLink, Navigate, Outlet, useNavigate } from 'react-router-dom'

export default function Layout() {
    const navigate = useNavigate()
    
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
                    <NavLink to="/requests">Requests</NavLink>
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
