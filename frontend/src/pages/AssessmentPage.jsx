import { useEffect, useMemo, useState } from 'react'
import { Link, useNavigate } from 'react-router-dom'
import { assessmentApi } from '../services/api.js'
import './assessment.css'

const frequencyOptions = [['never', 'Never'], ['rarely', 'Rarely'], ['sometimes', 'Sometimes'], ['often', 'Often'], ['always', 'Always']]
const steps = [
  {
    title: 'Sleep habits',
    description: 'Think about your usual week. These answers describe your starting point; there are no right or wrong answers.',
    questions: [
      { key: 'averageSleepHours', label: 'About how many hours do you sleep on an average night?', type: 'number', min: 1, max: 16, step: 0.5, suffix: 'hours', help: 'A rough estimate is fine.' },
      { key: 'bedtimeConsistency', label: 'How consistent is your usual bedtime?', options: [['consistent', 'About the same most nights'], ['mostly_consistent', 'Similar on most nights'], ['varies', 'It varies from night to night']] },
      { key: 'sleepQuality', label: 'How would you describe your sleep quality?', options: [['very_poor', 'Very poor'], ['poor', 'Poor'], ['fair', 'Fair'], ['good', 'Good'], ['very_good', 'Very good']] },
      { key: 'bedtimeScreenUse', label: 'How often do you use a screen in the hour before bed?', options: frequencyOptions },
    ],
  },
  {
    title: 'Physical activity',
    description: 'Include movement that feels comfortable and appropriate for you.',
    questions: [
      { key: 'activityDaysPerWeek', label: 'On how many days in a usual week do you do physical activity?', type: 'number', min: 0, max: 7, step: 1, suffix: 'days' },
      { key: 'activityMinutesPerSession', label: 'About how many minutes does a typical session last?', type: 'number', min: 0, max: 300, step: 5, suffix: 'minutes' },
      { key: 'dailyMovement', label: 'Which best describes your general daily movement?', options: [['mostly_sitting', 'Mostly sitting'], ['some_movement', 'Some movement through the day'], ['active', 'Active through much of the day'], ['very_active', 'Very active most of the day']] },
      { key: 'exerciseExperience', label: 'Which best describes your exercise experience?', options: [['new', 'New to regular exercise'], ['returning', 'Returning after a break'], ['regular', 'Regularly active']] },
    ],
  },
  {
    title: 'Nutrition habits',
    description: 'This is about your routines and experience, not calorie targets or diet rules.',
    questions: [
      { key: 'mealRegularity', label: 'How often are your meals at fairly regular times?', options: [['usually_regular', 'Usually regular'], ['sometimes_irregular', 'Sometimes irregular'], ['often_irregular', 'Often irregular']] },
      { key: 'fruitVegetableFrequency', label: 'How often do you include fruit or vegetables in a day?', options: [['less_than_daily', 'Less than daily'], ['1_to_2_daily', 'About 1–2 times a day'], ['3_to_4_daily', 'About 3–4 times a day'], ['5_or_more_daily', '5 or more times a day']] },
      { key: 'waterCupsPerDay', label: 'About how many cups of water do you drink in a day?', type: 'number', min: 0, max: 24, step: 1, suffix: 'cups', help: 'An estimate only; needs vary from person to person.' },
      { key: 'foodHabitChallenge', label: 'What most often makes food routines difficult?', options: [['planning', 'Planning meals'], ['time', 'Limited time'], ['variety', 'Finding variety'], ['remembering', 'Remembering regular meals'], ['no_major_challenge', 'No major challenge right now']] },
    ],
  },
  {
    title: 'Digital wellbeing',
    description: 'Estimate recreational use; work or study screen time does not need to be included.',
    questions: [
      { key: 'recreationalScreenHours', label: 'About how many hours of recreational screen time do you have each day?', type: 'number', min: 0, max: 18, step: 0.5, suffix: 'hours' },
      { key: 'socialMediaFrequency', label: 'How often do you check or use social media?', options: [['rarely', 'Rarely'], ['some_days', 'Some days'], ['daily', 'Daily'], ['many_times_daily', 'Many times a day']] },
      { key: 'phoneBeforeSleep', label: 'How often is your phone in use just before you sleep?', options: frequencyOptions },
      { key: 'screenControlDifficulty', label: 'How difficult is it to stop unnecessary screen use when you intend to?', options: [['not_at_all', 'Not at all difficult'], ['a_little', 'A little difficult'], ['somewhat', 'Somewhat difficult'], ['often', 'Often difficult']] },
    ],
  },
  {
    title: 'Mental wellbeing',
    description: 'These are general self-reflections, not a mental health assessment or diagnosis.',
    questions: [
      { key: 'selfReportedStress', label: 'How would you describe your current day-to-day stress?', options: [['low', 'Low'], ['moderate', 'Moderate'], ['high', 'High'], ['very_high', 'Very high']] },
      { key: 'relaxationFrequency', label: 'How often do you make time for relaxation or mindfulness?', options: [['never', 'Never'], ['less_than_weekly', 'Less than weekly'], ['weekly', 'About weekly'], ['several_times_weekly', 'Several times a week'], ['daily', 'Daily']] },
      { key: 'perceivedStressManagement', label: 'How manageable does daily stress feel to you?', options: [['very_difficult', 'Very difficult to manage'], ['difficult', 'Difficult to manage'], ['mostly_manageable', 'Mostly manageable'], ['manageable', 'Manageable']] },
    ],
  },
  {
    title: 'Personal goals',
    description: 'Choose the areas that matter most to you. You can select more than one.',
    questions: [
      { key: 'goals', label: 'What would you like to focus on during your 30 days?', type: 'checkboxes', options: [
        ['improve_sleep', 'Improve my sleep routine'],
        ['increase_activity', 'Become more physically active'],
        ['improve_meal_consistency', 'Improve meal consistency'],
        ['reduce_screen_time', 'Reduce unnecessary screen time'],
        ['manage_stress', 'Build stress-management habits'],
        ['build_daily_routines', 'Build consistent daily routines'],
      ] },
    ],
  },
]

const emptyAnswers = {
  averageSleepHours: '', bedtimeConsistency: '', sleepQuality: '', bedtimeScreenUse: '',
  activityDaysPerWeek: '', activityMinutesPerSession: '', dailyMovement: '', exerciseExperience: '',
  mealRegularity: '', fruitVegetableFrequency: '', waterCupsPerDay: '', foodHabitChallenge: '',
  recreationalScreenHours: '', socialMediaFrequency: '', phoneBeforeSleep: '', screenControlDifficulty: '',
  selfReportedStress: '', relaxationFrequency: '', perceivedStressManagement: '', goals: [],
}

function editableAnswers(value = {}) {
  const answers = { ...emptyAnswers }
  for (const key of Object.keys(emptyAnswers)) {
    if (key !== 'goals' && value[key] !== undefined) answers[key] = value[key]
  }
  answers.goals = [...(value.goals || [])]
  return answers
}

function Question({ question, value, onChange, error }) {
  if (question.type === 'number') {
    return <label className="assessment-field">
      <span>{question.label}</span>
      {question.help && <small>{question.help}</small>}
      <span className="number-control"><input type="number" min={question.min} max={question.max} step={question.step} value={value ?? ''} onChange={(event) => onChange(event.target.value)} aria-invalid={Boolean(error)} /><span>{question.suffix}</span></span>
      {error && <small className="assessment-field-error">{error}</small>}
    </label>
  }

  if (question.type === 'checkboxes') {
    return <fieldset className="assessment-field goal-options">
      <legend>{question.label}</legend>
      {question.options.map(([option, label]) => <label className="choice-card" key={option}>
        <input type="checkbox" checked={value.includes(option)} onChange={() => onChange(value.includes(option) ? value.filter((item) => item !== option) : [...value, option])} />
        <span>{label}</span>
      </label>)}
      {error && <small className="assessment-field-error">{error}</small>}
    </fieldset>
  }

  return <label className="assessment-field">
    <span>{question.label}</span>
    <select value={value ?? ''} onChange={(event) => onChange(event.target.value)} aria-invalid={Boolean(error)}>
      <option value="" disabled>Select an answer</option>
      {question.options.map(([option, label]) => <option key={option} value={option}>{label}</option>)}
    </select>
    {error && <small className="assessment-field-error">{error}</small>}
  </label>
}

export function AssessmentPage() {
  const navigate = useNavigate()
  const [assessment, setAssessment] = useState(null)
  const [answers, setAnswers] = useState(emptyAnswers)
  const [stepIndex, setStepIndex] = useState(0)
  const [loading, setLoading] = useState(true)
  const [saving, setSaving] = useState(false)
  const [error, setError] = useState('')
  const [fieldErrors, setFieldErrors] = useState({})
  const [started, setStarted] = useState(false)

  useEffect(() => {
    let active = true
    assessmentApi.getMine().then((current) => {
      if (active) setAssessment(current)
    }).catch((requestError) => {
      if (active) setError(requestError.message)
    }).finally(() => {
      if (active) setLoading(false)
    })
    return () => { active = false }
  }, [])

  const step = steps[stepIndex]
  const progress = useMemo(() => ((stepIndex + 1) / steps.length) * 100, [stepIndex])

  function begin(retake = false) {
    setAnswers(editableAnswers(retake ? assessment : undefined))
    setStarted(true)
    setError('')
  }

  function setAnswer(key, value) {
    setAnswers((current) => ({ ...current, [key]: value }))
    setFieldErrors((current) => ({ ...current, [key]: '' }))
  }

  function validateCurrentStep() {
    const nextErrors = {}
    for (const question of step.questions) {
      const value = answers[question.key]
      if (question.type === 'number') {
        const number = Number(value)
        if (value === '' || !Number.isFinite(number) || number < question.min || number > question.max || (question.step === 0.5 && number * 2 % 1 !== 0)) {
          nextErrors[question.key] = `Enter a value from ${question.min} to ${question.max}.`
        }
      } else if (question.type === 'checkboxes' && value.length === 0) {
        nextErrors[question.key] = 'Choose at least one goal.'
      } else if (!value) {
        nextErrors[question.key] = 'Choose an answer to continue.'
      }
    }
    setFieldErrors(nextErrors)
    return Object.keys(nextErrors).length === 0
  }

  async function submitAssessment() {
    setSaving(true)
    setError('')
    const payload = { ...answers,
      averageSleepHours: Number(answers.averageSleepHours),
      activityDaysPerWeek: Number(answers.activityDaysPerWeek),
      activityMinutesPerSession: Number(answers.activityMinutesPerSession),
      waterCupsPerDay: Number(answers.waterCupsPerDay),
      recreationalScreenHours: Number(answers.recreationalScreenHours),
    }
    try {
      const saved = assessment ? await assessmentApi.update(payload) : await assessmentApi.create(payload)
      setAssessment(saved)
      navigate('/assessment/summary', { state: { assessment: saved }, replace: true })
    } catch (requestError) {
      setError(requestError.message)
    } finally {
      setSaving(false)
    }
  }

  if (loading) return <main className="center-state">Loading your baseline…</main>

  if (!started) return <main className="assessment-shell">
    <header className="assessment-topbar"><Link className="wordmark" to="/dashboard"><span className="wordmark-icon">R</span> REBOOT</Link><Link className="text-button" to="/dashboard">Back to dashboard</Link></header>
    <section className="assessment-intro">
      <p className="eyebrow">Your starting point</p>
      <h1>A little reflection. A clearer next step.</h1>
      <p className="assessment-lead">This short baseline helps you notice your current routines across sleep, movement, food, screens, and wellbeing.</p>
      <div className="assessment-note"><strong>About 5 minutes</strong><span>Six short sections · save and update whenever you need</span></div>
      <p className="assessment-disclaimer">This is for lifestyle reflection and habit support. It does not diagnose a condition or provide medical advice.</p>
      {error && <p className="form-error" role="alert">{error}</p>}
      {assessment ? <div className="assessment-intro-actions"><Link className="secondary-button" to="/assessment/summary" state={{ assessment }}>View saved baseline</Link><button className="primary-button" onClick={() => begin(true)}>Retake assessment <span aria-hidden="true">→</span></button></div>
        : <button className="primary-button assessment-start" onClick={() => begin()}>Begin assessment <span aria-hidden="true">→</span></button>}
    </section>
  </main>

  return <main className="assessment-shell">
    <header className="assessment-topbar"><Link className="wordmark" to="/dashboard"><span className="wordmark-icon">R</span> REBOOT</Link><Link className="text-button" to="/dashboard">Exit assessment</Link></header>
    <section className="assessment-form-card">
      <div className="assessment-progress-row"><span>Section {stepIndex + 1} of {steps.length}</span><span>{Math.round(progress)}% complete</span></div>
      <div className="assessment-progress" role="progressbar" aria-valuenow={stepIndex + 1} aria-valuemin="1" aria-valuemax={steps.length} aria-label="Assessment progress"><span style={{ width: `${progress}%` }} /></div>
      <p className="eyebrow">Lifestyle baseline</p>
      <h1>{step.title}</h1>
      <p className="assessment-step-description">{step.description}</p>
      {error && <p className="form-error" role="alert">{error}</p>}
      <div className="assessment-questions">
        {step.questions.map((question) => <Question key={question.key} question={question} value={answers[question.key]} onChange={(value) => setAnswer(question.key, value)} error={fieldErrors[question.key]} />)}
      </div>
      <div className="assessment-navigation">
        <button className="secondary-button" disabled={stepIndex === 0 || saving} onClick={() => { setFieldErrors({}); setStepIndex((value) => value - 1) }}>Back</button>
        {stepIndex < steps.length - 1
          ? <button className="primary-button" onClick={() => { if (validateCurrentStep()) setStepIndex((value) => value + 1) }}>Continue <span aria-hidden="true">→</span></button>
          : <button className="primary-button" disabled={saving} onClick={() => { if (validateCurrentStep()) void submitAssessment() }}>{saving ? 'Saving your baseline…' : 'Save my baseline'} <span aria-hidden="true">→</span></button>}
      </div>
    </section>
    <p className="assessment-disclaimer">Your answers are private to your REBOOT account. Wellness education and habit support, not diagnosis or medical treatment.</p>
  </main>
}
