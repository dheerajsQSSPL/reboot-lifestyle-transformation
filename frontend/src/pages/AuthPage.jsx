import { useState } from 'react'
import { Link, useNavigate } from 'react-router-dom'
import { useAuth } from '../state/AuthContext.jsx'

export function AuthPage({ mode }) {
  const registering = mode === 'register'
  const { login, register } = useAuth()
  const navigate = useNavigate()
  const [error, setError] = useState('')
  const [busy, setBusy] = useState(false)

  async function handleSubmit(event) {
    event.preventDefault()
    setError('')
    setBusy(true)
    const data = new FormData(event.currentTarget)
    try {
      if (registering) {
        await register({ fullName: data.get('fullName'), email: data.get('email'), password: data.get('password') })
      } else {
        await login({ email: data.get('email'), password: data.get('password') })
      }
      navigate('/dashboard', { replace: true })
    } catch (submitError) {
      setError(submitError.message)
    } finally {
      setBusy(false)
    }
  }

  return (
    <main className="auth-shell">
      <section className="auth-story" aria-label="About REBOOT">
        <Link className="wordmark" to="/login"><span className="wordmark-icon">R</span> REBOOT</Link>
        <div className="story-copy">
          <p className="eyebrow">A little better, every day</p>
          <h1>Build a life that feels like yours.</h1>
          <p>Small, sustainable habits across sleep, movement, food, and wellbeing. Start where you are.</p>
        </div>
        <p className="wellness-note">Wellness education and habit support — not medical advice.</p>
      </section>
      <section className="auth-panel">
        <div className="mobile-brand"><span className="wordmark-icon">R</span> REBOOT</div>
        <div className="form-wrap">
          <p className="eyebrow">Your next chapter starts here</p>
          <h2>{registering ? 'Create your account' : 'Welcome back'}</h2>
          <p className="form-intro">{registering ? 'Make space for the habits that matter.' : 'Pick up where you left off.'}</p>
          <form onSubmit={handleSubmit}>
            {registering && <label>Full name<input name="fullName" autoComplete="name" minLength="2" maxLength="100" required /></label>}
            <label>Email address<input name="email" type="email" autoComplete="email" maxLength="254" required /></label>
            <label>Password<input name="password" type="password" autoComplete={registering ? 'new-password' : 'current-password'} minLength={registering ? 12 : 1} maxLength="128" required />{registering && <span className="field-hint">Use at least 12 characters.</span>}</label>
            {error && <p className="form-error" role="alert">{error}</p>}
            <button className="primary-button flex w-full items-center justify-between rounded-lg font-semibold transition-colors disabled:cursor-wait disabled:opacity-60" type="submit" disabled={busy}>{busy ? 'Please wait…' : registering ? 'Create account' : 'Sign in'} <span aria-hidden="true">↗</span></button>
          </form>
          <p className="switch-auth">{registering ? 'Already have an account?' : 'New to REBOOT?'} <Link to={registering ? '/login' : '/register'}>{registering ? 'Sign in' : 'Create an account'}</Link></p>
        </div>
      </section>
    </main>
  )
}
