import { createContext, useContext, useEffect, useState } from 'react'
import { authApi } from '../services/api.js'

const AuthContext = createContext(null)

export function AuthProvider({ children }) {
  const [user, setUser] = useState(null)
  const [loading, setLoading] = useState(true)

  useEffect(() => {
    authApi.currentUser().then(setUser).catch(() => setUser(null)).finally(() => setLoading(false))
  }, [])

  const value = {
    user,
    loading,
    async login(details) { const signedIn = await authApi.login(details); setUser(signedIn); return signedIn },
    async register(details) { const created = await authApi.register(details); setUser(created); return created },
    async logout() { try { await authApi.logout() } finally { setUser(null) } },
  }

  return <AuthContext.Provider value={value}>{children}</AuthContext.Provider>
}

export function useAuth() {
  const value = useContext(AuthContext)
  if (!value) throw new Error('useAuth must be used inside AuthProvider.')
  return value
}
