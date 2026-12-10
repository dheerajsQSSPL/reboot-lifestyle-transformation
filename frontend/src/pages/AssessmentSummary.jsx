import { useEffect, useState } from 'react'
import { Link, useLocation } from 'react-router-dom'
import { assessmentApi } from '../services/api.js'
import './assessment.css'

const frequencyLabels = { never: 'Never', rarely: 'Rarely', sometimes: 'Sometimes', often: 'Often', always: 'Always' }
const answerLabels = {
  bedtimeConsistency: { consistent: 'About the same most nights', mostly_consistent: 'Similar on most nights', varies: 'Varies from night to night' },
  sleepQuality: { very_poor: 'Very poor', poor: 'Poor', fair: 'Fair', good: 'Good', very_good: 'Very good' },
  bedtimeScreenUse: frequencyLabels,
  dailyMovement: { mostly_sitting: 'Mostly sitting', some_movement: 'Some movement through the day', active: 'Active through much of the day', very_active: 'Very active most of the day' },
  exerciseExperience: { new: 'New to regular exercise', returning: 'Returning after a break', regular: 'Regularly active' },
  mealRegularity: { usually_regular: 'Usually regular', sometimes_irregular: 'Sometimes irregular', often_irregular: 'Often irregular' },
  fruitVegetableFrequency: { less_than_daily: 'Less than daily', '1_to_2_daily': 'About 1–2 times a day', '3_to_4_daily': 'About 3–4 times a day', '5_or_more_daily': '5 or more times a day' },
  foodHabitChallenge: { planning: 'Planning meals', time: 'Limited time', variety: 'Finding variety', remembering: 'Remembering regular meals', no_major_challenge: 'No major challenge right now' },
  socialMediaFrequency: { rarely: 'Rarely', some_days: 'Some days', daily: 'Daily', many_times_daily: 'Many times a day' },
  phoneBeforeSleep: frequencyLabels,
  screenControlDifficulty: { not_at_all: 'Not at all difficult', a_little: 'A little difficult', somewhat: 'Somewhat difficult', often: 'Often difficult' },
  selfReportedStress: { low: 'Low', moderate: 'Moderate', high: 'High', very_high: 'Very high' },
  relaxationFrequency: { never: 'Never', less_than_weekly: 'Less than weekly', weekly: 'About weekly', several_times_weekly: 'Several times a week', daily: 'Daily' },
  perceivedStressManagement: { very_difficult: 'Very difficult to manage', difficult: 'Difficult to manage', mostly_manageable: 'Mostly manageable', manageable: 'Manageable' },
}
const goalLabels = {
  improve_sleep: 'Improve my sleep routine', increase_activity: 'Become more physically active',
  improve_meal_consistency: 'Improve meal consistency', reduce_screen_time: 'Reduce unnecessary screen time',
  manage_stress: 'Build stress-management habits', build_daily_routines: 'Build consistent daily routines',
}

function display(field, value) {
  if (field === 'averageSleepHours') return `${value} hours per night`
  if (field === 'activityDaysPerWeek') return `${value} ${value === 1 ? 'day' : 'days'} per week`
  if (field === 'activityMinutesPerSession') return `${value} minutes per session`
  if (field === 'waterCupsPerDay') return `About ${value} cups per day`
  if (field === 'recreationalScreenHours') return `About ${value} hours per day`
  return answerLabels[field]?.[value] || value
}

const groups = [
  { title: 'Sleep habits', answers: [['averageSleepHours', 'Average sleep'], ['bedtimeConsistency', 'Bedtime consistency'], ['sleepQuality', 'Sleep quality'], ['bedtimeScreenUse', 'Screen use before bed']] },
  { title: 'Physical activity', answers: [['activityDaysPerWeek', 'Active days'], ['activityMinutesPerSession', 'Typical session'], ['dailyMovement', 'Daily movement'], ['exerciseExperience', 'Exercise experience']] },
  { title: 'Nutrition habits', answers: [['mealRegularity', 'Meal regularity'], ['fruitVegetableFrequency', 'Fruit and vegetables'], ['waterCupsPerDay', 'Water estimate'], ['foodHabitChallenge', 'Food routine challenge']] },
  { title: 'Digital wellbeing', answers: [['recreationalScreenHours', 'Recreational screen time'], ['socialMediaFrequency', 'Social media use'], ['phoneBeforeSleep', 'Phone before sleep'], ['screenControlDifficulty', 'Screen-use control']] },
  { title: 'Mental wellbeing', answers: [['selfReportedStress', 'Self-reported stress'], ['relaxationFrequency', 'Relaxation practice'], ['perceivedStressManagement', 'Managing daily stress']] },
]

export function AssessmentSummary() {
  const location = useLocation()
  const [assessment, setAssessment] = useState(location.state?.assessment || null)
  const [loading, setLoading] = useState(!location.state?.assessment)
  const [error, setError] = useState('')

  useEffect(() => {
    if (assessment) return
    let active = true
    assessmentApi.getMine().then((saved) => {
      if (active) {
        setAssessment(saved)
        if (!saved) setError('There is no saved baseline yet. Start your assessment to create one.')
      }
    }).catch((requestError) => {
      if (active) setError(requestError.message)
    }).finally(() => {
      if (active) setLoading(false)
    })
    return () => { active = false }
  }, [assessment])

  if (loading) return <main className="center-state">Loading your baseline…</main>
  if (!assessment) return <main className="assessment-shell"><p className="form-error" role="alert">{error}</p><Link className="primary-button" to="/assessment">Go to assessment <span aria-hidden="true">→</span></Link></main>

  return <main className="assessment-shell">
    <header className="assessment-topbar"><Link className="wordmark" to="/dashboard"><span className="wordmark-icon">R</span> REBOOT</Link><Link className="text-button" to="/dashboard">Dashboard</Link></header>
    <section className="assessment-summary-head">
      <p className="eyebrow">Your baseline is saved</p>
      <h1>A starting point, in your own words.</h1>
      <p>This is a snapshot of the routines you described. Use it to choose small steps that feel right for you.</p>
      <p className="summary-date">Updated {new Date(assessment.updatedAt).toLocaleDateString(undefined, { year: 'numeric', month: 'long', day: 'numeric' })}</p>
    </section>
    <div className="assessment-summary-grid">
      {groups.map((group) => <section className="summary-card" key={group.title}><h2>{group.title}</h2><dl>{group.answers.map(([field, label]) => <div className="summary-answer" key={field}><dt>{label}</dt><dd>{display(field, assessment[field])}</dd></div>)}</dl></section>)}
      <section className="summary-card goals-summary"><h2>Your chosen goals</h2><ul>{assessment.goals.map((goal) => <li key={goal}>{goalLabels[goal] || goal}</li>)}</ul></section>
    </div>
    <p className="assessment-disclaimer">This baseline is for lifestyle reflection and habit support. It is not a health score, diagnosis, or prediction of medical outcomes.</p>
    <div className="summary-actions"><Link className="secondary-button" to="/dashboard">Back to dashboard</Link><Link className="primary-button" to="/assessment">Review or retake <span aria-hidden="true">→</span></Link></div>
  </main>
}
