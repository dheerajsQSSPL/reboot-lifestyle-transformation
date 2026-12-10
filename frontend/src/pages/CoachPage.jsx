import { useEffect, useState } from 'react'
import { Link } from 'react-router-dom'
import { coachApi } from '../services/api.js'
import './coach.css'

function Message({ reply }) {
  return <article className={`coach-reply coach-reply-${reply.source}`}>
    <p className="coach-reply-label">{reply.source === 'ai' ? 'AI-generated guidance' : reply.source === 'safety' ? 'Safety guidance' : 'Deterministic guidance'}</p>
    <p className="coach-reply-text">{reply.message}</p>
    {reply.dataPeriod && <small>Period or context range: {reply.dataPeriod}</small>}
    {reply.contextSharedWithProvider && <small>Your approved summary was included in an OpenAI request for this response.</small>}
  </article>
}

export function CoachPage() {
  const [status, setStatus] = useState(null)
  const [consent, setConsent] = useState(null)
  const [loading, setLoading] = useState(true)
  const [savingConsent, setSavingConsent] = useState(false)
  const [error, setError] = useState('')
  const [message, setMessage] = useState('')
  const [messages, setMessages] = useState([])
  const [busy, setBusy] = useState(false)
  const [suggestions, setSuggestions] = useState(null)
  const [progress, setProgress] = useState(null)
  const [period, setPeriod] = useState('7d')

  async function loadStatus() {
    setLoading(true); setError('')
    try {
      const [currentStatus, currentConsent] = await Promise.all([coachApi.getStatus(), coachApi.getConsent()])
      setStatus(currentStatus); setConsent(currentConsent)
    } catch (failure) { setError(failure.message) }
    finally { setLoading(false) }
  }
  useEffect(() => { loadStatus() }, [])

  async function updateConsent(isGranted) {
    setSavingConsent(true); setError('')
    try {
      const updated = await coachApi.setConsent(isGranted)
      setConsent(updated)
      setStatus((current) => current ? { ...current, consentGranted: updated.isGranted, consentUpdatedAt: updated.updatedAt, consentPolicyVersion: updated.policyVersion } : current)
    } catch (failure) { setError(failure.message) }
    finally { setSavingConsent(false) }
  }

  async function sendMessage(event) {
    event.preventDefault()
    const trimmed = message.trim()
    if (!trimmed || busy) return
    setBusy(true); setError(''); setMessages((current) => [...current, { role: 'user', message: trimmed }]); setMessage('')
    try { const reply = await coachApi.chat(trimmed); setMessages((current) => [...current, { role: 'coach', reply }]) }
    catch (failure) { setError(failure.message); setMessage(trimmed) }
    finally { setBusy(false) }
  }

  async function loadSuggestions() {
    setBusy(true); setError('')
    try { setSuggestions(await coachApi.getDailySuggestions()) }
    catch (failure) { setError(failure.message) }
    finally { setBusy(false) }
  }

  async function loadProgress() {
    setBusy(true); setError('')
    try { setProgress(await coachApi.getProgressSummary(period)) }
    catch (failure) { setError(failure.message) }
    finally { setBusy(false) }
  }

  return <main className="dashboard-shell coach-shell">
    <header className="topbar"><Link className="wordmark" to="/dashboard"><span className="wordmark-icon">R</span> REBOOT</Link><Link className="text-link" to="/dashboard">← Dashboard</Link></header>
    <nav className="dashboard-nav" aria-label="Main navigation"><Link to="/dashboard">Overview</Link><Link to="/challenge">Challenge</Link><Link to="/tracking">Daily tracking</Link><Link to="/analytics">Analytics</Link><Link to="/coach" aria-current="page">AI coach</Link><Link to="/assessment">Assessment</Link></nav>
    <section className="welcome-block coach-welcome"><p className="eyebrow">Optional wellness support</p><h1>Your lifestyle coach</h1><p>Practical ideas for routines and habits, grounded in the data you choose to share.</p></section>

    {loading && <p className="panel-state" role="status">Checking coach availability…</p>}
    {error && <div className="panel-state error-state" role="alert"><p>{error}</p><button type="button" className="secondary-button" onClick={loadStatus}>Retry</button></div>}
    {status && consent && <>
      <section className="coach-privacy" aria-labelledby="coach-privacy-title">
        <div className="coach-status-line"><span className={status.isConfigured ? 'coach-status-dot ready' : 'coach-status-dot'} aria-hidden="true" />
          <span>{status.isConfigured ? 'OpenAI is configured; individual requests can still fail.' : 'OpenAI is not configured. Deterministic guidance remains available.'}</span></div>
        <h2 id="coach-privacy-title">Choose whether to share a summary</h2>
        <p>When you grant consent and then ask a question or request suggestions/progress, REBOOT sends that request plus a short summary of relevant saved assessment answers, challenge details, and bounded 7- or 30-day analytics to OpenAI. It does not send your name, email, account ID, password, token, or full tracking history.</p>
        <p>OpenAI processes submitted information under the terms and settings of the configured provider account. REBOOT does not save coach messages; they stay in this page's memory until you leave or refresh. You can withdraw consent at any time. A request already in progress may finish.</p>
        <div className="coach-consent-actions">
        {consent.isGranted
            ? <><span className="consent-enabled">Personalized sharing is enabled.</span><button type="button" className="secondary-button" disabled={savingConsent || busy} onClick={() => updateConsent(false)}>{savingConsent ? 'Saving…' : 'Withdraw consent'}</button></>
            : <><span className="consent-disabled">Personalized sharing is off. No question or personal summary is sent to OpenAI.</span><button type="button" className="primary-button" disabled={savingConsent} onClick={() => updateConsent(true)}>{savingConsent ? 'Saving…' : 'I agree to share relevant summaries with OpenAI'}</button></>}
        </div>
        {consent.updatedAt && <small className="consent-meta">Consent {consent.isGranted ? 'granted' : 'withdrawn'} · {new Date(consent.updatedAt).toLocaleString()} · policy {consent.policyVersion}</small>}
      </section>

      <section className="coach-tools-grid" aria-label="Coach tools">
          <article className="coach-tool-card"><div><p className="eyebrow">Small steps</p><h2>Daily suggestions</h2><p>Ask for up to three practical ideas. Without consent, suggestions stay generic and no personal context is sent to OpenAI.</p></div><button type="button" className="secondary-button" disabled={busy} onClick={loadSuggestions}>{busy ? 'Working…' : 'Get suggestions'}</button>
          {suggestions && <Message reply={suggestions} />}</article>
        <article className="coach-tool-card"><div><p className="eyebrow">Your records</p><h2>Progress explanation</h2><p>Request an explanation of recorded progress in a bounded period. Missing records are not treated as zero or failure.</p></div><div className="coach-progress-actions"><label htmlFor="coach-period">Period</label><select id="coach-period" value={period} onChange={(event) => setPeriod(event.target.value)}><option value="7d">Last 7 days</option><option value="30d">Last 30 days</option></select><button type="button" className="secondary-button" disabled={busy} onClick={loadProgress}>{busy ? 'Working…' : 'Summarize progress'}</button></div>
          {progress && <Message reply={progress} />}</article>
      </section>

      <section className="coach-chat-panel" aria-labelledby="coach-chat-title">
        <div className="section-heading"><div><p className="eyebrow">Ask a question</p><h2 id="coach-chat-title">A conversation for today</h2></div></div>
        <div className="coach-messages" aria-live="polite" aria-relevant="additions">
          {!messages.length && <p className="muted-copy">Try asking about a sleep routine, daily movement, screen habits, or staying consistent. This coach offers general wellness education, not medical care.</p>}
          {messages.map((item, index) => item.role === 'user'
            ? <p className="coach-user-message" key={`user-${index}`}>{item.message}</p>
            : <Message key={`coach-${index}`} reply={item.reply} />)}
          {busy && <p className="coach-loading" role="status">Preparing a practical response…</p>}
        </div>
        <form className="coach-chat-form" onSubmit={sendMessage}>
          <label htmlFor="coach-message">Your question <span>{message.length}/2000</span></label>
          <textarea id="coach-message" value={message} maxLength={2000} onChange={(event) => setMessage(event.target.value)} rows={3} placeholder="What small step could help me build a steadier routine?" disabled={busy} />
          <button type="submit" className="primary-button" disabled={busy || !message.trim()}>{busy ? 'Sending…' : 'Send question'}</button>
        </form>
      </section>
    </>}
    <footer className="dashboard-footer">REBOOT offers wellness education and habit support, not diagnosis or medical treatment.</footer>
  </main>
}
