import { Icon } from './Icon'

type StatCardProps = {
  label: string
  value: number
  hint: string
  tone: string
  icon: 'tasks' | 'checkCircle' | 'arrow' | 'check'
}

export function StatCard({ label, value, hint, tone, icon }: StatCardProps) {
  return (
    <article className="stat-card">
      <div className={`stat-icon ${tone}`}>
        <Icon name={icon} size={20} />
      </div>
      <p>{label}</p>
      <div className="stat-value-row">
        <strong>{value}</strong>
      </div>
      <div className="stat-footer">{hint}</div>
    </article>
  )
}
