import { useCallback, useEffect, useState } from 'react'
import { Link } from 'react-router-dom'
import { trackingApi } from '../services/api.js'
import './tracking.css'

const emptyForm = {
  sleepDurationMinutes: '', sleepQuality: '', mealsRecorded: '', fruitVegetablesIncluded: '', waterCupsEstimate: '',
  recreationalScreenTimeMinutes: '', socialMediaTimeMinutes: '', screenFreeBeforeBed: '',
}

const categories = [
  ['Sleep', 'sleep'], ['Physical activity', 'physicalActivity'], ['Nutrition', 'nutrition'],
  ['Digital wellbeing', 'digitalWellbeing'], ['Habits', 'habits'],
]

const activityTypes = [
  ['walking', 'Walking'], ['running', 'Running'], ['cycling', 'Cycling'],
  ['strength_training', 'Strength training'], ['yoga', 'Yoga'], ['other', 'Other'],
]

function formFrom(record) {
  if (!record) return emptyForm
  return Object.fromEntries(Object.keys(emptyForm).map((key) => {
    const value = record[key]
    if (value === null || value === undefined) return [key, '']
    if (key === 'fruitVegetablesIncluded' || key === 'screenFreeBeforeBed') return [key, value ? 'yes' : 'no']
    return [key, String(value)]
  }))
}

function dateLabel(date) {
  return new Intl.DateTimeFormat(undefined, { weekday: 'long', year: 'numeric', month: 'long', day: 'numeric', timeZone: 'UTC' })
    .format(new Date(`${date}T12:00:00Z`))
}

export function TrackingPage() {
  const [todayDate, setTodayDate] = useState('')
  const [selectedDate, setSelectedDate] = useState('')
  const [tracking, setTracking] = useState(null)
  const [form, setForm] = useState(emptyForm)
  const [habits, setHabits] = useState([])
  const [history, setHistory] = useState([])
  const [hasMore, setHasMore] = useState(false)
  const [historyPage, setHistoryPage] = useState(1)
  const [activityForm, setActivityForm] = useState({ activityType: 'walking', durationMinutes: '', intensity: '' })
  const [loading, setLoading] = useState(true)
  const [dayLoading, setDayLoading] = useState(false)
  const [pending, setPending] = useState('')
  const [error, setError] = useState('')
  const [notice, setNotice] = useState('')

  const load = useCallback(async () => {
    setLoading(true); setError('')
    try {
      const [today, catalog, firstPage] = await Promise.all([
        trackingApi.getToday(), trackingApi.getHabits(), trackingApi.getHistory(1, 20),
      ])
      setTodayDate(today.trackingDate)
      setSelectedDate(today.trackingDate)
      setTracking(today.tracking)
      setForm(formFrom(today.tracking))
      setHabits(catalog)
      setHistory(firstPage.records)
      setHasMore(firstPage.hasMore)
      setHistoryPage(firstPage.page)
    } catch (e) { setError(e.message) } finally { setLoading(false) }
  }, [])

  useEffect(() => { load() }, [load])

  useEffect(() => {
    if (!selectedDate || !todayDate || selectedDate === todayDate) return
    let active = true
    setDayLoading(true); setError(''); setNotice('')
    trackingApi.getDate(selectedDate).then((record) => {
      if (!active) return
      setTracking(record)
      setForm(formFrom(record))
    }).catch((e) => { if (active) setError(e.message) }).finally(() => { if (active) setDayLoading(false) })
    return () => { active = false }
  }, [selectedDate, todayDate])

  function setField(field, value) { setForm((current) => ({ ...current, [field]: value })) }

  function changesFor(fields) {
    const changes = {}; const clearFields = []
    for (const field of fields) {
      const value = form[field]
      if (value === '') {
        if (tracking?.[field] !== null && tracking?.[field] !== undefined) clearFields.push(field)
      } else if (field === 'fruitVegetablesIncluded' || field === 'screenFreeBeforeBed') {
        changes[field] = value === 'yes'
      } else {
        changes[field] = Number(value)
      }
    }
    if (clearFields.length) changes.clearFields = clearFields
    return changes
  }

  async function saveCategory(category, fields) {
    if (pending || selectedDate !== todayDate) return
    const changes = changesFor(fields)
    if (!Object.keys(changes).length) { setNotice('There are no changes to save in this section.'); return }
    setPending(category); setError(''); setNotice('')
    try {
      const updated = await trackingApi.patchToday(changes)
      setTracking(updated); setForm(formFrom(updated)); setNotice('Changes saved for this UTC day.')
    } catch (e) { setError(e.message) } finally { setPending('') }
  }

  async function addActivity(event) {
    event.preventDefault()
    if (pending || !selectedDate) return
    setPending('activity'); setError(''); setNotice('')
    try {
      const updated = await trackingApi.addActivity(selectedDate, {
        activityType: activityForm.activityType,
        durationMinutes: Number(activityForm.durationMinutes),
        intensity: activityForm.intensity || null,
      })
      setTracking(updated); setActivityForm((value) => ({ ...value, durationMinutes: '' })); setNotice('Activity added.')
      refreshHistory()
    } catch (e) { setError(e.message) } finally { setPending('') }
  }

  async function removeActivity(activityId) {
    if (pending) return
    setPending(activityId); setError(''); setNotice('')
    try { setTracking(await trackingApi.removeActivity(selectedDate, activityId)); setNotice('Activity removed.'); refreshHistory() }
    catch (e) { setError(e.message) } finally { setPending('') }
  }

  async function toggleHabit(code, isCompleted) {
    if (pending) return
    setPending(`habit:${code}`); setError(''); setNotice('')
    try { setTracking(await trackingApi.setHabit(selectedDate, code, isCompleted)); setNotice('Habit updated.'); refreshHistory() }
    catch (e) { setError(e.message) } finally { setPending('') }
  }

  async function refreshHistory(page = 1, append = false) {
    try {
      const result = await trackingApi.getHistory(page, 20)
      setHistory((current) => append ? [...current, ...result.records] : result.records)
      setHistoryPage(result.page); setHasMore(result.hasMore)
    } catch (e) { setError(e.message) }
  }

  async function openHistoryDate(date) {
    setSelectedDate(date); setNotice('')
    if (date === todayDate) {
      try {
        const response = await trackingApi.getToday()
        setTracking(response.tracking); setForm(formFrom(response.tracking))
      } catch (e) { setError(e.message) }
    }
  }

  if (loading) return <main className="tracking-shell"><p role="status">Loading your daily tracking…</p></main>
  const isToday = selectedDate === todayDate
  const habitEntries = tracking?.habits || []
  const categoryStatus = tracking?.categories
  const sleepFields = ['sleepDurationMinutes', 'sleepQuality']
  const nutritionFields = ['mealsRecorded', 'fruitVegetablesIncluded', 'waterCupsEstimate']
  const digitalFields = ['recreationalScreenTimeMinutes', 'socialMediaTimeMinutes', 'screenFreeBeforeBed']

  return <main className="tracking-shell">
    <header className="tracking-header"><Link className="wordmark" to="/dashboard"><span className="wordmark-icon">R</span> REBOOT</Link><nav aria-label="Main navigation"><Link className="text-button" to="/challenge">Challenge</Link><Link className="text-button" to="/dashboard">Dashboard</Link></nav></header>
    <section className="tracking-intro"><p className="eyebrow">Daily lifestyle log · UTC calendar</p><h1>Notice your day, one detail at a time.</h1><p>Save only what you want to track. These estimates and habit notes are for personal reflection, not diagnosis or medical advice.</p></section>
    {error && <p className="tracking-alert" role="alert">{error}</p>}
    {notice && <p className="tracking-notice" role="status">{notice}</p>}
    <div className="tracking-datebar"><div><p className="eyebrow">{isToday ? 'Today · UTC' : 'Past day · UTC'}</p><h2>{selectedDate ? dateLabel(selectedDate) : 'UTC date unavailable'}</h2></div><Link to="/challenge" className="tracking-challenge-link">Open challenge <span aria-hidden="true">→</span></Link></div>
    <div className="tracking-status-grid" aria-label="Tracking category status">{categories.map(([label, key]) => <div className="tracking-status" key={key}><span>{label}</span><strong className={categoryStatus?.[key] ? 'recorded' : ''}>{categoryStatus?.[key] ? 'Recorded' : 'Not yet logged'}</strong></div>)}</div>

    {dayLoading ? <p role="status" className="tracking-loading">Loading the selected date…</p> : <div className="tracking-layout">
      <div className="tracking-sections">
        <section className="tracking-card">
          <div className="tracking-card-title"><div><p className="eyebrow">Optional section</p><h2>Sleep</h2></div><span>{categoryStatus?.sleep ? 'Recorded' : 'Optional'}</span></div>
          <div className="tracking-fields two-columns"><label>Sleep duration <span className="input-with-unit"><input type="number" min="0" max="1440" step="1" value={form.sleepDurationMinutes} onChange={(e) => setField('sleepDurationMinutes', e.target.value)} disabled={!isToday || Boolean(pending)} placeholder="e.g. 450" /><small>minutes</small></span></label><label>Self-reported quality<select value={form.sleepQuality} onChange={(e) => setField('sleepQuality', e.target.value)} disabled={!isToday || Boolean(pending)}><option value="">Choose if you wish</option><option value="very_poor">Very poor</option><option value="poor">Poor</option><option value="fair">Fair</option><option value="good">Good</option><option value="very_good">Very good</option></select></label></div>
          <button className="tracking-save" onClick={() => saveCategory('sleep', sleepFields)} disabled={!isToday || Boolean(pending)}>{pending === 'sleep' ? 'Saving…' : 'Save sleep'}</button>
        </section>

        <section className="tracking-card">
          <div className="tracking-card-title"><div><p className="eyebrow">Optional section</p><h2>Physical activity</h2></div><span>{tracking?.activities?.length ? `${tracking.activities.length} entries` : 'Optional'}</span></div>
          <form className="tracking-fields activity-form" onSubmit={addActivity}>
            <label>Activity type<select required value={activityForm.activityType} onChange={(e) => setActivityForm({ ...activityForm, activityType: e.target.value })} disabled={Boolean(pending)}>{activityTypes.map(([value, label]) => <option key={value} value={value}>{label}</option>)}</select></label>
            <label>Duration <span className="input-with-unit"><input required type="number" min="1" max="600" step="1" value={activityForm.durationMinutes} onChange={(e) => setActivityForm({ ...activityForm, durationMinutes: e.target.value })} disabled={Boolean(pending)} placeholder="e.g. 30" /><small>minutes</small></span></label>
            <label>Perceived intensity <span className="optional-label">optional</span><select value={activityForm.intensity} onChange={(e) => setActivityForm({ ...activityForm, intensity: e.target.value })} disabled={Boolean(pending)}><option value="">Not recorded</option><option value="light">Light</option><option value="moderate">Moderate</option><option value="vigorous">Vigorous</option></select></label>
            <button className="tracking-save" type="submit" disabled={Boolean(pending)}>{pending === 'activity' ? 'Adding…' : 'Add activity'}</button>
          </form>
          <ul className="activity-list">{tracking?.activities?.map((activity) => <li key={activity.id}><div><strong>{activity.activityType.replaceAll('_', ' ')}</strong><span>{activity.durationMinutes} min{activity.intensity ? ` · ${activity.intensity}` : ''}</span></div><button type="button" onClick={() => removeActivity(activity.id)} disabled={Boolean(pending)} aria-label={`Remove ${activity.activityType.replaceAll('_', ' ')} activity`}>{pending === activity.id ? 'Removing…' : 'Remove'}</button></li>)}</ul>
          {!tracking?.activities?.length && <p className="tracking-empty-note">No activity entries yet. Add an activity if you want to record one.</p>}
        </section>

        <section className="tracking-card">
          <div className="tracking-card-title"><div><p className="eyebrow">Optional section</p><h2>Nutrition</h2></div><span>{categoryStatus?.nutrition ? 'Recorded' : 'Optional'}</span></div>
          <div className="tracking-fields two-columns"><label>Meals recorded<select value={form.mealsRecorded} onChange={(e) => setField('mealsRecorded', e.target.value)} disabled={!isToday || Boolean(pending)}><option value="">Not recorded</option>{Array.from({ length: 13 }, (_, n) => <option key={n} value={n}>{n}</option>)}</select></label><label>Included fruit or vegetables?<select value={form.fruitVegetablesIncluded} onChange={(e) => setField('fruitVegetablesIncluded', e.target.value)} disabled={!isToday || Boolean(pending)}><option value="">Not recorded</option><option value="yes">Yes</option><option value="no">No</option></select></label><label>Estimated water <span className="optional-label">optional</span><span className="input-with-unit"><input type="number" min="0" max="24" step="1" value={form.waterCupsEstimate} onChange={(e) => setField('waterCupsEstimate', e.target.value)} disabled={!isToday || Boolean(pending)} placeholder="e.g. 5" /><small>cups</small></span><small className="field-help">A rough estimate only; this is not a target.</small></label></div>
          <button className="tracking-save" onClick={() => saveCategory('nutrition', nutritionFields)} disabled={!isToday || Boolean(pending)}>{pending === 'nutrition' ? 'Saving…' : 'Save nutrition'}</button>
        </section>

        <section className="tracking-card">
          <div className="tracking-card-title"><div><p className="eyebrow">Optional section</p><h2>Digital wellbeing</h2></div><span>{categoryStatus?.digitalWellbeing ? 'Recorded' : 'Optional'}</span></div>
          <p className="field-help">Screen time below means your estimate of recreational use, not total device usage.</p>
          <div className="tracking-fields two-columns"><label>Estimated recreational screen time <span className="input-with-unit"><input type="number" min="0" max="1080" step="1" value={form.recreationalScreenTimeMinutes} onChange={(e) => setField('recreationalScreenTimeMinutes', e.target.value)} disabled={!isToday || Boolean(pending)} placeholder="e.g. 120" /><small>minutes</small></span></label><label>Social media time <span className="optional-label">optional</span><span className="input-with-unit"><input type="number" min="0" max="1080" step="1" value={form.socialMediaTimeMinutes} onChange={(e) => setField('socialMediaTimeMinutes', e.target.value)} disabled={!isToday || Boolean(pending)} placeholder="e.g. 45" /><small>minutes</small></span></label><label>Screen-free before bed?<select value={form.screenFreeBeforeBed} onChange={(e) => setField('screenFreeBeforeBed', e.target.value)} disabled={!isToday || Boolean(pending)}><option value="">Not recorded</option><option value="yes">Yes</option><option value="no">No</option></select></label></div>
          <button className="tracking-save" onClick={() => saveCategory('digital', digitalFields)} disabled={!isToday || Boolean(pending)}>{pending === 'digital' ? 'Saving…' : 'Save digital wellbeing'}</button>
        </section>

        <section className="tracking-card">
          <div className="tracking-card-title"><div><p className="eyebrow">Predefined REBOOT habits</p><h2>Habits</h2></div><span>{categoryStatus?.habits ? 'Started' : 'Optional'}</span></div>
          <ul className="habit-list">{habits.map((habit) => {
            const entry = habitEntries.find((saved) => saved.code === habit.code)
            return <li key={habit.code}><label><input type="checkbox" checked={Boolean(entry?.isCompleted)} disabled={Boolean(pending)} onChange={(e) => toggleHabit(habit.code, e.target.checked)} /><span>{habit.title}</span></label>{pending === `habit:${habit.code}` && <small role="status">Saving…</small>}</li>
          })}</ul>
          <p className="field-help">These habit notes are separate from challenge task completion.</p>
        </section>
      </div>

      <aside className="tracking-history"><div className="tracking-card-title"><div><p className="eyebrow">Your saved days</p><h2>History</h2></div></div>
        {!history.length && <p className="tracking-empty-note">Saved dates will appear here.</p>}
        <ul>{history.map((record) => <li key={record.id}><button type="button" className={selectedDate === record.trackingDate ? 'history-selected' : ''} onClick={() => openHistoryDate(record.trackingDate)} aria-current={selectedDate === record.trackingDate ? 'date' : undefined}><strong>{dateLabel(record.trackingDate)}</strong><span>{record.activities.length} activities · {record.habits.filter((habit) => habit.isCompleted).length} habits completed</span></button></li>)}</ul>
        {hasMore && <button className="tracking-more" onClick={() => refreshHistory(historyPage + 1, true)} disabled={Boolean(pending)}>Load older days</button>}
      </aside>
    </div>}
    <footer className="tracking-footer">Lifestyle tracking supports personal reflection. It does not diagnose a condition or prescribe treatment, diet, hydration or exercise.</footer>
  </main>
}
