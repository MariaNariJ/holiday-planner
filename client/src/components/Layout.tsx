import { useCallback, useEffect, useState } from 'react'
import { NavLink, Navigate, Outlet, useNavigate } from 'react-router-dom'
import { api } from '../api/client'
import { loadPendingCancellations } from '../api/cancellations'
import { loadPendingTransfers } from '../api/transfers'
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
        // Requests, cancellations and transfers
        Promise.all([api.api.approvalsGet({ status: 'pending' }), loadPendingCancellations(), loadPendingTransfers()])
            .then(([res, cancellations, transfers]) =>
                setPendingCount(res.data.length + cancellations.length + transfers.length),
            )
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

    const isEmployee = role === 'employee'
    // Role shown under the name
    const roleLabel = isAccounting ? 'Accounting' : isSystemOwner ? 'System owner' : 'Employee'

    // Same sidebar for every role; the links depend on the role
    return (
        <div className="shell">
            <aside className="sidebar">
                <span className="brand">Business Esbjerg</span>
                <nav aria-label="Main menu" className="sidebarNav">
                    {isEmployee && (
                        <>
                            <NavLink to="/my-holiday">My holiday</NavLink>
                            <NavLink to="/my-work-schedule">My work schedule</NavLink>
                        </>
                    )}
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
                    {/* Who is away */}
                    {(isEmployee || isAccounting) && <NavLink to="/team-calendar">Team calendar</NavLink>}
                    {(isAccounting || isSystemOwner) && <NavLink to="/employees">Employees</NavLink>}
                    {isAccounting && <NavLink to="/liability">Holiday liability</NavLink>}
                    {isSystemOwner && <NavLink to="/days-off">Days off</NavLink>}
                    {isSystemOwner && <NavLink to="/rules">Holiday rules</NavLink>}
                </nav>
                <div className="sidebarFooter">
                    {/* Who is logged in */}
                    <p className="userInfo">
                        <span className="userName">{userName ?? 'Signed in'}</span>
                        <span className="userRole">{roleLabel}</span>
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