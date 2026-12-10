import { Navigate, Route, Routes } from 'react-router-dom'
import { useAuth } from './state/AuthContext.jsx'
import { AuthPage } from './pages/AuthPage.jsx'
import { Dashboard } from './pages/Dashboard.jsx'
import { AssessmentPage } from './pages/AssessmentPage.jsx'
import { AssessmentSummary } from './pages/AssessmentSummary.jsx'
import { ChallengePage } from './pages/ChallengePage.jsx'
import { TrackingPage } from './pages/TrackingPage.jsx'
import { AnalyticsPage } from './pages/AnalyticsPage.jsx'
import { CoachPage } from './pages/CoachPage.jsx'

function ProtectedRoute({ children }) {
  const { user, loading } = useAuth()
  if (loading) return <main className="center-state">Checking your session…</main>
  return user ? children : <Navigate to="/login" replace />
}

export default function App() {
  const { user } = useAuth()
  return (
    <Routes>
      <Route path="/login" element={user ? <Navigate to="/dashboard" replace /> : <AuthPage mode="login" />} />
      <Route path="/register" element={user ? <Navigate to="/dashboard" replace /> : <AuthPage mode="register" />} />
      <Route path="/dashboard" element={<ProtectedRoute><Dashboard /></ProtectedRoute>} />
      <Route path="/analytics" element={<ProtectedRoute><AnalyticsPage /></ProtectedRoute>} />
      <Route path="/coach" element={<ProtectedRoute><CoachPage /></ProtectedRoute>} />
      <Route path="/assessment" element={<ProtectedRoute><AssessmentPage /></ProtectedRoute>} />
      <Route path="/assessment/summary" element={<ProtectedRoute><AssessmentSummary /></ProtectedRoute>} />
      <Route path="/challenge" element={<ProtectedRoute><ChallengePage /></ProtectedRoute>} />
      <Route path="/tracking" element={<ProtectedRoute><TrackingPage /></ProtectedRoute>} />
      <Route path="*" element={<Navigate to={user ? '/dashboard' : '/login'} replace />} />
    </Routes>
  )
}
