import type { Page } from '../App'
import { Icon } from '../components/Icon'
import { StatCard } from '../components/StatCard'
import { TaskStatusBadge } from '../components/TaskStatusBadge'
import type { Task } from '../types'
import { formatDueDate, greeting, isOverdue, percent } from '../utils'

type DashboardPageProps = {
  tasks: Task[]
  userName: string
  onNewTask: () => void
  onNavigate: (page: Page) => void
  onComplete: (task: Task) => void
  onEdit: (task: Task) => void
}

function focusMessage(progress: number, total: number) {
  if (total === 0) return { title: 'Comece agora!', text: 'Crie sua primeira tarefa para acompanhar o progresso.' }
  if (progress === 100) return { title: 'Tudo concluído!', text: 'Você terminou todas as tarefas. Hora de descansar.' }
  if (progress >= 50) return { title: 'Bom trabalho!', text: 'Você já passou da metade. Continue nesse ritmo.' }
  return { title: 'Vamos lá!', text: 'Conclua uma tarefa de cada vez para ganhar ritmo.' }
}

export function DashboardPage({ tasks, userName, onNewTask, onNavigate, onComplete, onEdit }: DashboardPageProps) {
  const total = tasks.length
  const pending = tasks.filter((task) => task.status === 'pending').length
  const inProgress = tasks.filter((task) => task.status === 'in-progress').length
  const completed = tasks.filter((task) => task.status === 'completed').length
  const overdue = tasks.filter((task) => task.status !== 'completed' && isOverdue(task.dueDate)).length
  const progress = percent(completed, total)
  const message = focusMessage(progress, total)
  const today = new Date().toLocaleDateString('pt-BR', { weekday: 'long', day: 'numeric', month: 'long', year: 'numeric' })
  const firstName = userName.split(' ')[0]

  return (
    <div className="page-content">
      <header className="page-header">
        <div>
          <p className="eyebrow">{today.toUpperCase()}</p>
          <h1>
            {greeting()}, {firstName} <span className="wave">✦</span>
          </h1>
          <p className="page-subtitle">Aqui está o resumo das suas tarefas.</p>
        </div>
        <button className="button primary" onClick={onNewTask}>
          <Icon name="plus" size={17} />
          Nova tarefa
        </button>
      </header>

      <section className="stats-grid" aria-label="Resumo de tarefas">
        <StatCard
          label="Total de tarefas"
          value={total}
          hint={overdue > 0 ? `${overdue} atrasada${overdue > 1 ? 's' : ''}` : 'Nenhuma atrasada'}
          tone="blue"
          icon="tasks"
        />
        <StatCard label="Pendentes" value={pending} hint={`${percent(pending, total)}% do total`} tone="amber" icon="arrow" />
        <StatCard label="Em andamento" value={inProgress} hint={`${percent(inProgress, total)}% do total`} tone="coral" icon="arrow" />
        <StatCard label="Concluídas" value={completed} hint={`${progress}% do total`} tone="green" icon="check" />
      </section>

      <section className="dashboard-grid">
        <div className="section-panel recent-panel">
          <div className="panel-heading">
            <div>
              <h2>Tarefas recentes</h2>
              <p>As últimas tarefas adicionadas ao seu workspace.</p>
            </div>
            <button className="text-button" onClick={() => onNavigate('tasks')}>
              Ver todas <Icon name="arrow" size={15} />
            </button>
          </div>

          <div className="task-list">
            {tasks.slice(0, 4).map((task) => (
              <div className="task-row" key={task.id}>
                <button
                  className={`task-check ${task.status === 'completed' ? 'done' : ''}`}
                  onClick={() => onComplete(task)}
                  aria-label={task.status === 'completed' ? `Reabrir ${task.title}` : `Concluir ${task.title}`}
                >
                  <Icon name="check" size={15} />
                </button>
                <div className="task-info">
                  <strong className={task.status === 'completed' ? 'completed-title' : ''}>{task.title}</strong>
                  <span>{task.description || 'Sem descrição'}</span>
                </div>
                <TaskStatusBadge status={task.status} />
                <time className={task.status !== 'completed' && isOverdue(task.dueDate) ? 'overdue' : ''}>
                  {formatDueDate(task.dueDate)}
                </time>
                <button className="icon-button" onClick={() => onEdit(task)} aria-label={`Editar ${task.title}`}>
                  <Icon name="edit" size={16} />
                </button>
              </div>
            ))}
            {total === 0 && <p className="empty-state">Nenhuma tarefa ainda. Clique em “Nova tarefa” para começar.</p>}
          </div>
        </div>

        <div className="section-panel focus-panel">
          <div className="panel-heading">
            <div>
              <h2>Seu foco</h2>
              <p>Progresso geral</p>
            </div>
          </div>
          <div className="focus-number">
            <strong>{progress}%</strong>
            <span>de conclusão</span>
          </div>
          <div className="progress-track">
            <div className="progress-fill" style={{ width: `${progress}%` }} />
          </div>
          <div className="focus-meta">
            <span>
              <i className="legend-dot blue" />
              Tarefas feitas
            </span>
            <strong>
              {completed} de {total}
            </strong>
          </div>
          <div className="focus-note">
            <span>{message.title}</span> {message.text}
          </div>
        </div>
      </section>
    </div>
  )
}
