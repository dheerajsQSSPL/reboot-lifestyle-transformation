import { useEffect, useState } from 'react'
import { Link, useNavigate } from 'react-router-dom'
import { useAuth } from '../state/AuthContext.jsx'
import { analyticsApi } from '../services/api.js'
import './dashboard.css'

function displayMinutes(minutes) {
  if (minutes == null) return '—'
  const hours = Math.floor(minutes / 60)
  const rest = minutes % 60
  return hours ? `${hours}h ${rest}m` : `${rest}m`
}

function Metric({ label, value, detail }) {
  return <article className="metric-card"><span>{label}</span><strong>{value}</strong><small>{detail}</small></article>
}

function Navigation({ onLogout }) {
  return <nav className="dashboard-nav" aria-label="Main navigation">
    <Link to="/dashboard" aria-current="page">Overview</Link><Link to="/challenge">Challenge</Link>
    <Link to="/tracking">Daily tracking</Link><Link to="/analytics">Analytics</Link><Link to="/coach">AI coach</Link><Link to="/assessment">Assessment</Link>
    <button className="text-button" onClick={onLogout}>Log out</button>
  </nav>
}

export function Dashboard() {
  const { user, logout } = useAuth()
  const navigate = useNavigate()
  const [summary, setSummary] = useState(null)
  const [error, setError] = useState('')
  const [loading, setLoading] = useState(true)
  useEffect(() => { analyticsApi.getDashboard().then(setSummary).catch((failure) => setError(failure.message)).finally(() => setLoading(false)) }, [])
  async function handleLogout() { await logout(); navigate('/login', { replace: true }) }
  const firstName = user?.fullName?.trim().split(/\s+/)[0] || 'there'
  const date = summary?.utcDate ? new Date(`${summary.utcDate}T00:00:00Z`).toLocaleDateString(undefined, { weekday: 'long', month: 'long', day: 'numeric', timeZone: 'UTC' }) : ''
  const challenge = summary?.challenge

  return <main className="dashboard-shell">
    <header className="topbar"><Link className="wordmark" to="/dashboard"><span className="wordmark-icon">R</span> REBOOT</Link>
      <div className="profile"><span className="avatar" aria-hidden="true">{user?.fullName?.[0]?.toUpperCase()}</span><span className="profile-name">{user?.fullName}</span></div></header>
    <Navigation onLogout={handleLogout} />
    <section className="welcome-block"><p className="eyebrow">{date ? `Your day · ${date} UTC` : 'Your personal overview'}</p>
      <h1>Good to see you, {firstName}.</h1><p>Small steps add up. Here’s a view of what you’ve recorded so far.</p></section>
    {loading && <p className="panel-state" role="status">Loading your dashboard…</p>}
    {error && <div className="panel-state error-state" role="alert"><p>{error}</p><button className="secondary-button" onClick={() => { setError(''); setLoading(true); analyticsApi.getDashboard().then(setSummary).catch((failure) => setError(failure.message)).finally(() => setLoading(false)) }}>Try again</button></div>}
    {summary && <>
      <section className="dashboard-challenge">
        {challenge ? <><div className="challenge-heading"><div><p className="eyebrow">{challenge.status} challenge · Day {challenge.currentDay} of {challenge.totalDays}</p><h2>{challenge.currentPhase} phase</h2><p>{challenge.completedDays} days completed · {challenge.upcomingDays} upcoming</p></div><Link className="primary-button" to="/challenge">Continue challenge <span aria-hidden="true">→</span></Link></div>
          <div className="progress-track" role="progressbar" aria-label="Challenge task completion" aria-valuenow={challenge.completionPercent} aria-valuemin="0" aria-valuemax="100"><span style={{ width: `${challenge.completionPercent}%` }} /></div>
          <div className="progress-caption"><strong>{challenge.completionPercent}%</strong><span>{challenge.completedTasks} of {challenge.totalTasks} tasks complete</span></div>
          <div className="today-tasks"><h3>Today’s tasks</h3>{challenge.todayTasks.length ? challenge.todayTasks.map((task) => <div className="task-preview" key={task.id}><span className={task.isCompleted ? 'task-check complete' : 'task-check'} aria-hidden="true">{task.isCompleted ? '✓' : ''}</span><span>{task.title}</span><span className="task-status">{task.isCompleted ? 'Done' : 'To do'}</span></div>) : <p className="muted-copy">There are no challenge tasks scheduled for today.</p>}</div>
        </> : <><p className="eyebrow">Your challenge</p><h2>A personalized challenge starts with your assessment.</h2><p>Complete your baseline, then begin your 30-day plan.</p><Link className="primary-button" to={summary.hasAssessment ? '/challenge' : '/assessment'}>{summary.hasAssessment ? 'Start your challenge' : 'Complete assessment'} <span aria-hidden="true">→</span></Link></>}
      </section>
      <section className="dashboard-section"><div className="section-heading"><div><p className="eyebrow">Last 7 UTC days</p><h2>Lifestyle summary</h2></div><Link to="/analytics">Full analytics <span aria-hidden="true">→</span></Link></div>
        <div className="metric-grid">
          <Metric label="Recorded sleep average" value={summary.lifestyle.averageSleepMinutes == null ? '—' : `${(summary.lifestyle.averageSleepMinutes / 60).toFixed(1)} h`} detail={`${summary.lifestyle.sleepRecordedDays} days recorded`} />
          <Metric label="Recorded activity" value={summary.lifestyle.activityDays ? `${summary.lifestyle.totalActivityMinutes} min` : '—'} detail={`${summary.lifestyle.activityDays} days with activity`} />
          <Metric label="Recreational screen average" value={summary.lifestyle.averageRecreationalScreenMinutes == null ? '—' : displayMinutes(Math.round(summary.lifestyle.averageRecreationalScreenMinutes))} detail={`${summary.lifestyle.screenRecordedDays} days recorded`} />
          <Metric label="Nutrition logging" value={summary.lifestyle.nutritionConsistencyPercent == null ? '—' : `${Math.round(summary.lifestyle.nutritionConsistencyPercent)}%`} detail={`${summary.lifestyle.nutritionDays} of 7 days with nutrition data`} />
          <Metric label="Habit completion" value={summary.lifestyle.habitCompletionPercent == null ? '—' : `${Math.round(summary.lifestyle.habitCompletionPercent)}%`} detail={`${summary.lifestyle.completedHabitEntries} of ${summary.lifestyle.habitEntries} entries complete`} />
        </div>
      </section>
      <section className="dashboard-section weekly-section"><div className="section-heading"><div><p className="eyebrow">Daily records</p><h2>Your week at a glance</h2></div><span>{summary.lifestyle.trackingDays} days with records · {summary.lifestyle.daysWithoutTracking} without</span></div>
        <div className="week-grid">{Array.from({ length: 7 }, (_, index) => {
          const day = summary ? getDay(summary, index) : null
          return <article key={index} className={`week-day ${day?.hasTrackingRecord ? 'has-record' : ''}`}><span>{day ? new Date(`${day.date}T00:00:00Z`).toLocaleDateString(undefined, { weekday: 'short', timeZone: 'UTC' }) : '—'}</span><strong>{day?.activityMinutes == null ? '—' : `${day.activityMinutes}m`}</strong><small>Activity</small><small>{day?.sleepMinutes == null ? 'Sleep —' : `Sleep ${displayMinutes(day.sleepMinutes)}`}</small><small>{day?.recreationalScreenMinutes == null ? 'Screen —' : `Screen ${displayMinutes(day.recreationalScreenMinutes)}`}</small><small>{day?.completedHabits ? `${day.completedHabits}/${day.habitEntries} habits` : day?.hasTrackingRecord ? 'No habits' : 'No data'}</small><small>{day?.completedChallengeTasks == null ? 'No challenge' : `${day.completedChallengeTasks}/${day.challengeTasks} tasks`}</small></article>
        })}</div>
      </section>
      <section className="dashboard-section recent-grid"><article><div className="section-heading"><div><p className="eyebrow">Latest entries</p><h2>Recent tracking</h2></div><Link to="/tracking">Record today →</Link></div>{summary.recentTracking.length ? summary.recentTracking.map((item) => <div className="recent-row" key={item.date}><time dateTime={item.date}>{item.date}</time><span>{item.sleepMinutes == null ? 'Sleep —' : `Sleep ${displayMinutes(item.sleepMinutes)}`}</span><span>{item.activityMinutes == null ? 'Activity —' : `Activity ${item.activityMinutes}m`}</span></div>) : <p className="muted-copy">No lifestyle records yet. Add a record whenever you’re ready.</p>}</article>
        <article><div className="section-heading"><div><p className="eyebrow">Completed</p><h2>Recent challenge tasks</h2></div><Link to="/challenge">Open challenge →</Link></div>{summary.recentCompletedTasks.length ? summary.recentCompletedTasks.map((item, index) => <div className="recent-row" key={`${item.date}-${item.title}-${index}`}><time>{item.date}</time><span>{item.title}</span></div>) : <p className="muted-copy">No completed challenge tasks to show yet.</p>}</article>
        <article><div className="section-heading"><div><p className="eyebrow">Habit log</p><h2>Recent habit completions</h2></div><Link to="/tracking">Daily tracking →</Link></div>{summary.recentCompletedHabits.length ? summary.recentCompletedHabits.map((item, index) => <div className="recent-row" key={`${item.date}-${item.title}-${index}`}><time>{item.date}</time><span>{item.title}</span></div>) : <p className="muted-copy">No completed habit entries to show yet.</p>}</article>
      </section>
      <section className="dashboard-section insight-strip"><div><p className="eyebrow">A note from your records</p>{summary.lifestyle.sleepRecordedDays ? <p>You recorded sleep on {summary.lifestyle.sleepRecordedDays} of the last 7 days.</p> : <p>No sleep duration was recorded in the last 7 days.</p>}</div><Link className="secondary-button" to="/tracking">Record today’s data</Link><Link className="text-link" to="/assessment">View assessment</Link></section>
    </>}
    <footer className="dashboard-footer">REBOOT offers wellness education and habit support, not diagnosis or medical treatment.</footer>
  </main>
}

function getDay(summary, index) {
  const expected = new Date(`${summary.utcDate}T00:00:00Z`)
  expected.setUTCDate(expected.getUTCDate() - (6 - index))
  const key = expected.toISOString().slice(0, 10)
  return summary?.week?.find((day) => day.date === key) || null
}
