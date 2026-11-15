import { Navigate, Route, Routes } from 'react-router-dom'
import Layout from './components/Layout'
import LoginPage from './pages/LoginPage'
import MyHolidayPage from './pages/MyHolidayPage'
import RequestsPage from './pages/RequestsPage'
import { getUserRole } from './utils/auth'

export default function App() {
  return (
      <Routes>
        {/* No sidebar for login */}
        <Route path="/login" element={<LoginPage />} />

        {/* All other pages share the layout with the sidebar */}
        <Route element={<Layout />}>
          <Route path="/my-holiday" element={<MyHolidayPage />} />
            <Route
                path="/requests"
                element={
                    getUserRole() === 'accounting'
                        ? <RequestsPage />
                        : <Navigate to="/my-holiday" replace />
                }
            />
        </Route>

        {/* Anything else goes to login */}
        <Route path="*" element={<Navigate to="/login" replace />} />
      </Routes>
  )
}