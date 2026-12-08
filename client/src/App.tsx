import type { ReactNode } from 'react'
import { Navigate, Route, Routes } from 'react-router-dom'
import Layout from './components/Layout'
import LoginPage from './pages/LoginPage'
import MyHolidayPage from './pages/MyHolidayPage'
import ApprovalsPage from './pages/ApprovalsPage'
import { getUserRole, homePath, mustChangePassword } from './utils/auth'
import EmployeesPage from './pages/EmployeesPage'
import EmployeeDetailPage from './pages/EmployeeDetailPage'
import type { Role } from './types'
import DaysOffPage from './pages/DaysOffPage'
import MyWorkSchedulePage from './pages/MyWorkSchedulePage'
import RulesPage from './pages/RulesPage'
import TeamCalendarPage from './pages/TeamCalendarPage'
import MyLedgerPage from './pages/MyLedgerPage'
import LiabilityPage from './pages/LiabilityPage'
import ChangePasswordPage from './pages/ChangePasswordPage'


// Only lets in the given roles; everyone else goes to their own start page.
// Checks the role every time the route renders, not only when App first loads.
function RequireRole({ roles, children }: { roles: Role[]; children: ReactNode }) {
    if (mustChangePassword()) return <Navigate to="/change-password" replace />
    const role = getUserRole()
    return roles.includes(role as Role) ? children : <Navigate to={homePath(role)} replace />
}

export default function App() {
    return (
        <Routes>
            {/* No sidebar for login */}
            <Route path="/login" element={<LoginPage />} />
            {/* New users choose their own password before anything else; no sidebar either */}
            <Route path="/change-password" element={<ChangePasswordPage />} />
            {/* All other pages share the layout with the sidebar */}
            <Route element={<Layout />}>
                {/* Only employees have My holiday; accounting goes to Approvals */}
                <Route path="/my-holiday" element={<RequireRole roles={['employee']}><MyHolidayPage /></RequireRole>} />
                {/* Employee's own ledger month by month */}
                <Route path="/my-ledger" element={<RequireRole roles={['employee']}><MyLedgerPage /></RequireRole>} />
                {/* Employee's own schedule */}
                <Route path="/my-work-schedule" element={<RequireRole roles={['employee']}><MyWorkSchedulePage /></RequireRole>} />
                {/* Who is away; employees and accounting */}
                <Route path="/team-calendar" element={<RequireRole roles={['employee', 'accounting']}><TeamCalendarPage /></RequireRole>} />
                {/* Only accounting may open Approvals; employees are sent to their own page */}
                <Route path="/approvals" element={<RequireRole roles={['accounting']}><ApprovalsPage /></RequireRole>} />
                {/* Remaining hours for the company */}
                <Route path="/liability" element={<RequireRole roles={['accounting']}><LiabilityPage /></RequireRole>} />
                {/* Accounting may look, only the system owner may change (button is hidden for accounting) */}
                <Route path="/employees" element={<RequireRole roles={['accounting', 'system_owner']}><EmployeesPage /></RequireRole>} />
                {/* One employee; same roles as the list */}
                <Route path="/employees/:id" element={<RequireRole roles={['accounting', 'system_owner']}><EmployeeDetailPage /></RequireRole>} />
                {/* Only the system owner manages days off */}
                <Route path="/days-off" element={<RequireRole roles={['system_owner']}><DaysOffPage /></RequireRole>} />
                {/* Only the system owner changes the holiday rules */}
                <Route path="/rules" element={<RequireRole roles={['system_owner']}><RulesPage /></RequireRole>} />
            </Route>

            {/* Anything else goes to login */}
            <Route path="*" element={<Navigate to="/login" replace />} />
        </Routes>
    )
}