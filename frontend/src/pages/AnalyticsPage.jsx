import { useEffect, useState } from 'react'
import { Link } from 'react-router-dom'
import { analyticsApi } from '../services/api.js'
import './dashboard.css'

function TrendChart({ title, description, points, field, unit, color = '#2f725f' }) {
  const values = points.map((point) => point[field])
  const present = values.filter((value) => value != null)
  const max = Math.max(1, ...present)
  const min = Math.min(0, ...present)
  const span = Math.max(1, max - min)
  const xy = values.map((value, index) => value == null ? null : {
    x: points.length < 2 ? 160 : 16 + index * (288 / (points.length - 1)),
    y: 128 - ((value - min) / span) * 100,
    value,
  })
  const paths = []
  let segment = []
  xy.forEach((point) => { if (point) segment.push(`${segment.length ? 'L' : 'M'} ${point.x} ${point.y}`); else if (segment.length) { paths.push(segment.join(' ')); segment = [] } })
  if (segment.length) paths.push(segment.join(' '))
  return <article className="chart-card"><div className="chart-title"><div><h3>{title}</h3><p>{description}</p></div><span>{present.length} recorded days</span></div>
    {present.length ? <><svg className="trend-chart" viewBox="0 0 320 156" role="img" aria-label={`${title} trend in ${unit}. ${present.length} recorded days.`}>
      {[28, 78, 128].map((y) => <line key={y} x1="12" x2="308" y1={y} y2={y} className="chart-grid-line" />)}
      {paths.map((path, index) => <path key={index} d={path} fill="none" stroke={color} strokeWidth="3" strokeLinecap="round" strokeLinejoin="round" />)}
      {xy.map((point, index) => point && <circle key={points[index].date} cx={point.x} cy={point.y} r="4" fill={color}><title>{points[index].date}: {point.value} {unit}</title></circle>)}
      <text x="12" y="151">{points[0]?.date?.slice(5)}</text><text x="270" y="151">{points.at(-1)?.date?.slice(5)}</text>
    </svg><div className="chart-reading-list">{points.filter((point) => point[field] != null).slice(-7).map((point) => <span key={point.date}><time>{point.date.slice(5)}</time><strong>{point[field]} {unit}</strong></span>)}</div></> : <p className="chart-empty">No {title.toLowerCase()} recorded in this period.</p>}
  </article>
}

function BarList({ title, description, entries, value, suffix = '' }) {
  const max = Math.max(1, ...entries.map(value))
  return <article className="chart-card"><div className="chart-title"><div><h3>{title}</h3><p>{description}</p></div></div>
    {entries.length ? <div className="bar-list">{entries.map((entry) => { const amount = value(entry); return <div className="bar-item" key={entry.code || entry.activityType}><div><span>{entry.title || entry.activityType.replaceAll('_', ' ')}</span><strong>{entry.display || `${amount}${suffix}`}</strong></div><span className="bar-track"><span style={{ width: `${amount / max * 100}%` }} /></span></div> })}</div> : <p className="chart-empty">No entries recorded in this period.</p>}
  </article>
}

function Metric({ label, value, note }) { return <article className="metric-card"><span>{label}</span><strong>{value}</strong><small>{note}</small></article> }

export function AnalyticsPage() {
  const [period, setPeriod] = useState('7d')
  const [data, setData] = useState(null)
  const [error, setError] = useState('')
  const [loading, setLoading] = useState(true)
  useEffect(() => {
    let current = true
    setLoading(true); setError('')
    analyticsApi.getOverview(period).then((result) => { if (current) setData(result) })
      .catch((failure) => { if (current) setError(failure.message) })
      .finally(() => { if (current) setLoading(false) })
    return () => { current = false }
  }, [period])
  const days = data?.days || []
  const averageHours = data?.metrics.averageSleepMinutes == null ? '—' : `${(data.metrics.averageSleepMinutes / 60).toFixed(1)} h`
  const averageScreen = data?.metrics.averageRecreationalScreenMinutes == null ? '—' : `${Math.round(data.metrics.averageRecreationalScreenMinutes)} min`

  return <main className="dashboard-shell analytics-shell">
    <header className="topbar"><Link className="wordmark" to="/dashboard"><span className="wordmark-icon">R</span> REBOOT</Link><Link className="text-link" to="/dashboard">← Dashboard</Link></header>
    <nav className="dashboard-nav" aria-label="Main navigation"><Link to="/dashboard">Overview</Link><Link to="/challenge">Challenge</Link><Link to="/tracking">Daily tracking</Link><Link to="/analytics" aria-current="page">Analytics</Link><Link to="/coach">AI coach</Link><Link to="/assessment">Assessment</Link></nav>
    <section className="welcome-block analytics-welcome"><p className="eyebrow">Your records, clearly summarized</p><h1>Lifestyle analytics</h1><p>Only values you recorded are included. Blank days remain blank.</p></section>
    <div className="period-controls" role="group" aria-label="Analytics date range">
      {[['7d', 'Last 7 days'], ['30d', 'Last 30 days'], ['challenge', 'Challenge duration']].map(([key, label]) => <button key={key} className={period === key ? 'period-button selected' : 'period-button'} aria-pressed={period === key} onClick={() => setPeriod(key)}>{label}</button>)}
      {data && <span>{data.startDate} – {data.endDate} UTC</span>}
    </div>
    {loading && <p className="panel-state" role="status">Loading your analytics…</p>}
    {error && <p className="panel-state error-state" role="alert">{error}</p>}
    {data && <>
      <section className="metric-grid analytics-metrics">
        <Metric label="Average recorded sleep" value={averageHours} note={`${data.metrics.sleepRecordedDays} recorded days`} />
        <Metric label="Recorded activity" value={data.metrics.activityDays ? `${data.metrics.totalActivityMinutes} min` : '—'} note={`${data.metrics.activityDays} days with activity`} />
        <Metric label="Nutrition logging" value={data.metrics.nutritionConsistencyPercent == null ? '—' : `${Math.round(data.metrics.nutritionConsistencyPercent)}%`} note={`${data.metrics.nutritionDays} of ${days.length} days with data`} />
        <Metric label="Recreational screen average" value={averageScreen} note={`${data.metrics.screenRecordedDays} recorded days`} />
        <Metric label="Screen-free before bed" value={data.metrics.screenFreeBeforeBedRecordedDays ? `${Math.round(data.metrics.screenFreeBeforeBedDays / data.metrics.screenFreeBeforeBedRecordedDays * 100)}%` : '—'} note={`${data.metrics.screenFreeBeforeBedDays} of ${data.metrics.screenFreeBeforeBedRecordedDays} recorded days`} />
        <Metric label="Habit completion" value={data.metrics.habitCompletionPercent == null ? '—' : `${Math.round(data.metrics.habitCompletionPercent)}%`} note={`${data.metrics.completedHabitEntries} of ${data.metrics.habitEntries} entries`} />
        <Metric label="Tracking coverage" value={`${data.metrics.trackingDays} days`} note={`${data.metrics.daysWithoutTracking} days without a record`} />
      </section>
      <section className="insights-panel" aria-label="Personalized insights"><p className="eyebrow">From your recorded data</p><ul>{data.insights.map((insight) => <li key={insight}>{insight}</li>)}</ul></section>
      <section className="chart-grid">
        <TrendChart title="Sleep duration" description="Recorded sleep duration by UTC date. No clinical quality score." points={days} field="sleepMinutes" unit="min" color="#557b9a" />
        <TrendChart title="Physical activity" description="Daily total from saved activity entries. Missing activity remains unplotted." points={days} field="activityMinutes" unit="min" />
        <TrendChart title="Recreational screen time" description="Self-reported recreational screen minutes, not total device use." points={days} field="recreationalScreenMinutes" unit="min" color="#9a7155" />
        <TrendChart title="Fruit and vegetables" description="Dates where inclusion was recorded. Values show yes (1) or no (0)." points={days.map((day) => ({ ...day, fruitValue: day.fruitVegetablesIncluded == null ? null : Number(day.fruitVegetablesIncluded) }))} field="fruitValue" unit="recorded value" color="#66834f" />
        <TrendChart title="Hydration logging" description="Self-estimated cups logged per day; this is not a target or adequacy score." points={days} field="waterCupsEstimate" unit="cups" color="#557b9a" />
        <BarList title="Nutrition recording" description="Logged nutrition data, fruit/vegetable reflections, and water estimates." entries={days.filter((day) => day.nutritionRecorded).map((day) => ({ ...day, code: day.date, title: day.date, amount: Number(day.fruitVegetablesIncluded === true) + Number(day.waterCupsEstimate != null) + Number(day.mealsRecorded != null) }))} value={(day) => day.amount} suffix=" fields" />
        <BarList title="Activity categories" description="Total recorded minutes by activity category." entries={data.activityBreakdown} value={(item) => item.minutes} suffix=" min" />
        <BarList title="Predefined habits" description="Completed entries / saved entries for each habit." entries={data.habitBreakdown.filter((item) => item.entries > 0).map((item) => ({ ...item, amount: item.completed / item.entries * 100, display: `${item.completed} / ${item.entries} · ${Math.round(item.completed / item.entries * 100)}%` }))} value={(item) => item.amount} />
      </section>
      <p className="coverage-note">{data.metrics.trackingDays} of {days.length} calendar days have a tracking record. A missing record is not counted as zero activity or a missed habit.</p>
    </>}
    <footer className="dashboard-footer">REBOOT offers wellness education and habit support, not diagnosis or medical treatment.</footer>
  </main>
}
