import { useCallback, useEffect, useState } from 'react'
import { Link, useNavigate } from 'react-router-dom'
import { assessmentApi, challengeApi } from '../services/api.js'
import './challenge.css'

const phases = [
  { name: 'Awareness', days: 'Days 1–7', purpose: 'Understand your routines and begin with manageable actions.' },
  { name: 'Reset', days: 'Days 8–14', purpose: 'Try achievable routine improvements and healthier daily choices.' },
  { name: 'Strengthen', days: 'Days 15–21', purpose: 'Build consistency and progress gradually.' },
  { name: 'Sustain', days: 'Days 22–30', purpose: 'Keep sustainable routines and plan for your next 60 days.' },
]

export function ChallengePage() {
  const navigate = useNavigate()
  const [challenge, setChallenge] = useState(null)
  const [hasAssessment, setHasAssessment] = useState(false)
  const [selectedDay, setSelectedDay] = useState(null)
  const [loading, setLoading] = useState(true)
  const [starting, setStarting] = useState(false)
  const [pendingTask, setPendingTask] = useState(null)
  const [error, setError] = useState('')

  const load = useCallback(async () => {
    setLoading(true); setError('')
    try {
      const current = await challengeApi.getCurrent()
      setChallenge(current)
      if (!current) setHasAssessment(Boolean(await assessmentApi.getMine()))
      else setSelectedDay(current.days.find(day => day.date === new Date().toISOString().slice(0, 10))?.dayNumber || current.currentDayNumber)
    } catch (e) { setError(e.message) } finally { setLoading(false) }
  }, [])
  useEffect(() => { load() }, [load])

  async function start() {
    setStarting(true); setError('')
    try { setChallenge(await challengeApi.start()); setSelectedDay(1) } catch (e) { setError(e.message) } finally { setStarting(false) }
  }
  async function toggle(task) {
    if (pendingTask) return
    setPendingTask(task.id); setError('')
    try { setChallenge(await challengeApi.setTaskCompletion(task.id, !task.isCompleted)) } catch (e) { setError(e.message) } finally { setPendingTask(null) }
  }

  if (loading) return <main className="challenge-shell"><p role="status">Loading your challenge…</p></main>
  const day = challenge?.days.find(item => item.dayNumber === selectedDay)
  return <main className="challenge-shell">
    <header className="challenge-header"><Link className="wordmark" to="/dashboard"><span className="wordmark-icon">R</span> REBOOT</Link><nav aria-label="Main navigation"><Link className="text-button" to="/tracking">Daily tracking</Link> <Link className="text-button" to="/dashboard">Dashboard</Link></nav></header>
    <section className="challenge-heading"><p className="eyebrow">Your 30-day journey</p><h1>{challenge ? (challenge.status === 'Completed' ? 'You completed your challenge.' : 'Small steps, built around you.') : 'A challenge shaped around you.'}</h1><p>Personalized from your saved lifestyle assessment and chosen goals. These are gentle habit prompts for wellbeing education, not medical advice or a promise of health outcomes.</p></section>
    {error && <p className="challenge-error" role="alert">{error}</p>}
    {!challenge && !hasAssessment && <section className="challenge-empty"><h2>Start with your baseline</h2><p>Complete your lifestyle assessment so your challenge can reflect your routines and goals.</p><Link className="primary-button" to="/assessment">Complete assessment <span aria-hidden="true">→</span></Link></section>}
    {!challenge && hasAssessment && <>
      <section className="challenge-empty"><p className="eyebrow">A balanced, gradual plan</p><h2>Four phases, one day at a time</h2><p>Two short tasks per day draw from sleep, movement, nutrition, digital and mental wellbeing, with your selected goals included throughout.</p><button className="primary-button" onClick={start} disabled={starting}>{starting ? 'Starting…' : 'Start my 30-day challenge'} <span aria-hidden="true">→</span></button></section>
      <div className="phase-grid">{phases.map(phase => <article className="phase-card" key={phase.name}><span>{phase.days}</span><h2>{phase.name}</h2><p>{phase.purpose}</p></article>)}</div>
    </>}
    {challenge && <>
      <section className="challenge-progress"><div><p className="eyebrow">{challenge.status === 'Completed' ? 'Completed challenge' : `${challenge.currentPhase} · Day ${challenge.currentDayNumber} of 30`}</p><h2>{challenge.progress.completedTasks} of {challenge.progress.totalTasks} tasks complete</h2><p>{new Date(`${challenge.startDate}T00:00:00Z`).toLocaleDateString()} – {new Date(`${challenge.endDate}T00:00:00Z`).toLocaleDateString()}</p></div><strong>{challenge.progress.completionPercentage}%</strong><div className="progress-track" role="progressbar" aria-label="Challenge task completion" aria-valuenow={challenge.progress.completionPercentage} aria-valuemin="0" aria-valuemax="100"><span style={{ width: `${challenge.progress.completionPercentage}%` }} /></div></section>
      <div className="phase-grid overview-phases">{phases.map(phase => <article className={`phase-card ${challenge.currentPhase === phase.name && challenge.status === 'Active' ? 'phase-current' : ''}`} key={phase.name}><span>{phase.days}</span><h2>{phase.name}</h2><p>{phase.purpose}</p></article>)}</div>
      {challenge.status === 'Completed' ? <section className="challenge-empty"><h2>Carry forward what worked</h2><p>Review the habits that felt sustainable and choose what you want to continue over the next 60 days.</p><Link className="secondary-button" to="/assessment/summary">Review your baseline</Link><button className="primary-button" onClick={start} disabled={starting}>{starting ? 'Starting…' : 'Start another 30-day challenge'} <span aria-hidden="true">→</span></button></section> : <section className="challenge-days"><nav aria-label="Challenge days" className="day-list">{phases.map(phase => <section key={phase.name}><h2>{phase.name}</h2><div>{challenge.days.filter(item => item.phase === phase.name).map(item => <button key={item.id} className={`day-button ${item.dayNumber === selectedDay ? 'selected' : ''} ${item.isCompleted ? 'done' : ''}`} onClick={() => setSelectedDay(item.dayNumber)} aria-pressed={item.dayNumber === selectedDay} aria-label={`Day ${item.dayNumber}${item.isCompleted ? ', completed' : ''}`}>{item.dayNumber}{item.isCompleted ? ' ✓' : ''}</button>)}</div></section>)}</nav>
        <section className="day-tasks" aria-live="polite">{day && <><p className="eyebrow">Day {day.dayNumber} · {day.phase}</p><h2>{new Date(`${day.date}T00:00:00Z`).toLocaleDateString(undefined, { weekday: 'long', month: 'long', day: 'numeric', timeZone: 'UTC' })}</h2><ul>{day.tasks.map(task => <li key={task.id} className={task.isCompleted ? 'task-done' : ''}><label><input type="checkbox" checked={task.isCompleted} disabled={pendingTask !== null} onChange={() => toggle(task)} aria-label={`${task.isCompleted ? 'Undo' : 'Complete'}: ${task.title}`} /><span><small>{task.category.replace(/([A-Z])/g, ' $1')}</small><strong>{task.title}</strong><span>{task.description}</span></span></label>{pendingTask === task.id && <small role="status">Saving…</small>}</li>)}</ul></>}</section>
      </section>}
    </>}
    <footer className="challenge-disclaimer">REBOOT offers wellness education and habit support. It does not diagnose or treat medical conditions.</footer>
  </main>
}
