import type { ReactNode } from 'react'
import { Navigate, Route, Routes } from 'react-router-dom'
import Layout from './components/Layout'
import LoginPage from './pages/LoginPage'
import MyHolidayPage from './pages/MyHolidayPage'
import ApprovalsPage from './pages/ApprovalsPage'
import { getUserRole } from './utils/auth'
import EmployeesPage from './pages/EmployeesPage'

// Checks the role every time the route renders, not only when App first loads
function RequireAccounting({ children }: { children: ReactNode }) {
    return getUserRole() === 'accounting' ? children : <Navigate to="/my-holiday" replace />
}
// Accounting has no own holiday page
function RequireEmployee({ children }: { children: ReactNode }) {
    return getUserRole() === 'accounting' ? <Navigate to="/approvals" replace /> : children
}

export default function App() {
    return (
        <Routes>
            {/* No top bar for login */}
            <Route path="/login" element={<LoginPage />} />

            {/* All other pages share the layout with the top bar */}
            <Route element={<Layout />}>
                {/* Only employees have My holiday; accounting goes to Approvals */}
                <Route path="/my-holiday" element={<RequireEmployee><MyHolidayPage /></RequireEmployee>} />
                {/* Only accounting may open Approvals; employees are sent to their own page */}
                <Route path="/approvals" element={<RequireAccounting><ApprovalsPage /></RequireAccounting>} />
                {/* Only accounting may manage employees */}
                <Route path="/employees" element={<RequireAccounting><EmployeesPage /></RequireAccounting>} />
            </Route>

            {/* Anything else goes to login */}
            <Route path="*" element={<Navigate to="/login" replace />} />
        </Routes>
    )
}