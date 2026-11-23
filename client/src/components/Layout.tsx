import { useCallback, useEffect, useState } from 'react'
import { NavLink, Navigate, Outlet, useNavigate } from 'react-router-dom'
import { api } from '../api/client'
import { getUserName, getUserRole, isAuthenticated } from '../utils/auth'

// What the layout shares with the pages inside it
export type LayoutContext = { refreshPendingCount: () => void }

export default function Layout() {
    const navigate = useNavigate()
    const role = getUserRole()
    const isAccounting = role === 'accounting'
    const isSystemOwner = role === 'system_owner'
    const userName = getUserName()
    const [pendingCount, setPendingCount] = useState<number | null>(null)

    // Ask the API how many requests are waiting; only accounting needs it
    const refreshPendingCount = useCallback(() => {
        if (!isAccounting) return
        api.api
            .approvalsGet({ status: 'pending' })
            .then((res) => setPendingCount(res.data.length))
            .catch(() => setPendingCount(null))
    }, [isAccounting])

    // Load the count once when the layout is shown
    useEffect(() => {
        refreshPendingCount()
    }, [refreshPendingCount])

    // Pages inside the layout need login; send everyone else to the login page.
    if (!isAuthenticated()) {
        return <Navigate to="/login" replace />
    }

    function handleLogout() {
        sessionStorage.removeItem('token')
        navigate('/login', { replace: true })
    }

    const context: LayoutContext = { refreshPendingCount }

    // Accounting and the system owner get a sidebar
    if (isAccounting || isSystemOwner) {
        return (
            <div className="shell">
                <aside className="sidebar">
                    <span className="brand">Business Esbjerg</span>
                    <nav aria-label="Main menu" className="sidebarNav">
                        {isAccounting && (
                        <NavLink
                            to="/approvals"
                            aria-label={pendingCount ? `Absence requests, ${pendingCount} pending` : undefined}
                        >
                            Absence requests
                            {/* Badge only when something is waiting */}
                            {pendingCount ? <span className="badge">{pendingCount}</span> : null}
                        </NavLink>
                        )}
                        <NavLink to="/employees">Employees</NavLink>
                        {isSystemOwner && <NavLink to="/days-off">Days off</NavLink>}
                    </nav>
                    <div className="sidebarFooter">
                        {/* Who is logged in, so accounting and employees can tell them apart */}
                        <p className="userInfo">
                            <span className="userName">{userName ?? 'Signed in'}</span>
                            <span className="userRole">{isAccounting ? 'Accounting' : 'System owner'}</span>
                        </p>
                        <button type="button" onClick={handleLogout}>
                            Sign out
                        </button>
                    </div>
                </aside>

                <main className="content">
                    <Outlet context={context} />
                </main>
            </div>
        )
    }

    // Employees keep the top bar
    return (
        <>
            <header className="topbar">
                <span className="brand">Business Esbjerg</span>
                <nav aria-label="Main menu">
                    <NavLink to="/my-holiday">My holiday</NavLink>
                    <p className="userInfo">
                        <span className="userName">{userName ?? 'Signed in'}</span>
                        <span className="userRole">Employee</span>
                    </p>
                    <button type="button" onClick={handleLogout}>
                        Sign out
                    </button>
                </nav>
            </header>

            <main className="content">
                <Outlet context={context} />
            </main>
        </>
    )
}