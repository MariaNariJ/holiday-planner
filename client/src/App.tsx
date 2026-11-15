import { Navigate, Route, Routes } from 'react-router-dom'
import Layout from './components/Layout'
import LoginPage from './pages/LoginPage'
import MyHolidayPage from './pages/MyHolidayPage'
import ApprovalsPage from './pages/ApprovalsPage'
import { getUserRole } from './utils/auth'

export default function App() {
    return (
        <Routes>
            {/* No top bar for login */}
            <Route path="/login" element={<LoginPage />} />

            {/* All other pages share the layout with the top bar */}
            <Route element={<Layout />}>
                <Route path="/my-holiday" element={<MyHolidayPage />} />
                {/* Only accounting may open Approvals; employees are sent to their own page */}
                <Route
                    path="/approvals"
                    element={
                        getUserRole() === 'accounting'
                            ? <ApprovalsPage />
                            : <Navigate to="/my-holiday" replace />
                    }
                />
            </Route>

            {/* Anything else goes to login */}
            <Route path="*" element={<Navigate to="/login" replace />} />
        </Routes>
    )
}