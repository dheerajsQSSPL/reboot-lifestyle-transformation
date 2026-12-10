import { useNavigate } from 'react-router-dom'
import { Link } from 'react-router-dom'
import { useAuth } from '../state/AuthContext.jsx'
import './dashboard.css'

const areas = [
  { number: '01', title: 'Digital wellbeing', text: 'Create a calmer relationship with your screens.', icon: '◌' },
  { number: '02', title: 'Everyday nutrition', text: 'Build awareness around the way you fuel.', icon: '◒' },
  { number: '03', title: 'Move with care', text: 'Find movement that fits your life and energy.', icon: '↗' },
  { number: '04', title: 'Rest & reset', text: 'Make room for sleep and mental wellbeing.', icon: '☼' },
]

export function Dashboard() {
  const { user, logout } = useAuth()
  const navigate = useNavigate()
  async function handleLogout() { await logout(); navigate('/login', { replace: true }) }

  return (
    <main className="dashboard-shell">
      <header className="topbar">
        <a className="wordmark" href="/dashboard"><span className="wordmark-icon">R</span> REBOOT</a>
        <div className="profile"><span className="avatar" aria-hidden="true">{user?.fullName?.[0]?.toUpperCase()}</span><span className="profile-name">{user?.fullName}</span><button className="text-button" onClick={handleLogout}>Log out</button></div>
      </header>
      <section className="welcome-block">
        <p className="eyebrow">Your 30-day reset · Day 01</p>
        <h1>Good to see you, {user?.fullName?.split(' ')[0]}.</h1>
        <p>Progress isn’t a straight line. Today is simply a new place to begin.</p>
      </section>
      <section className="focus-card">
        <div><p className="eyebrow">A gentle place to start</p><h2>Build your 30-day challenge</h2><p>Start with your baseline, then explore a balanced plan shaped by the routines and goals you shared.</p><Link className="primary-button dashboard-assessment-link" to="/challenge">Open your challenge <span aria-hidden="true">→</span></Link><p><Link className="text-button" to="/tracking">Log today's lifestyle</Link></p><p><Link className="text-button" to="/assessment">Review lifestyle assessment</Link></p></div>
        <div className="focus-mark" aria-hidden="true">✳</div>
      </section>
      <section className="areas-section">
        <div className="section-heading"><div><p className="eyebrow">Your wellbeing, your way</p><h2>Four areas to explore</h2></div><span>01 — 04</span></div>
        <div className="area-grid grid grid-cols-2 gap-3 lg:grid-cols-4">{areas.map((area) => <article className="area-card" key={area.number}><span className="area-icon" aria-hidden="true">{area.icon}</span><span className="area-number">{area.number}</span><h3>{area.title}</h3><p>{area.text}</p></article>)}</div>
      </section>
      <footer className="dashboard-footer">REBOOT offers wellness education and habit support, not diagnosis or medical treatment. <span>Take what helps. Leave what doesn’t.</span></footer>
    </main>
  )
}
