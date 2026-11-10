import { NavLink, Outlet } from 'react-router-dom'

export default function Layout() {
    return (
        <>
            <header className="topbar">
                <span className="brand">Business Esbjerg</span>
                <nav aria-label="Main menu">
                    <NavLink to="/my-holiday">My holiday</NavLink>
                    <NavLink to="/requests">Requests</NavLink>
                    <NavLink to="/login">Sign out</NavLink>
                </nav>
            </header>

            <main className="content">
                <Outlet />
            </main>
        </>
    )
}