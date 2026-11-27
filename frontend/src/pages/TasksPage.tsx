import { useMemo, useState } from 'react'
import { Icon } from '../components/Icon'
import { TaskStatusBadge } from '../components/TaskStatusBadge'
import { statusLabels, statusOrder } from '../types'
import type { Task, TaskStatus } from '../types'
import { formatDueDate, isOverdue } from '../utils'

type SortMode = 'recent' | 'dueDate'

type TasksPageProps = {
  tasks: Task[]
  fixedStatus?: TaskStatus // quando definido, a página mostra só esse status (ex.: "Concluídas")
  eyebrow?: string
  title?: string
  subtitle?: string
  onNewTask: () => void
  onComplete: (task: Task) => void
  onEdit: (task: Task) => void
  onDelete: (task: Task) => void
}

// Ordena pelo prazo: tarefas sem prazo vão para o final
function byDueDate(a: Task, b: Task) {
  if (a.dueDate === b.dueDate) return 0
  if (a.dueDate === null) return 1
  if (b.dueDate === null) return -1
  return a.dueDate.localeCompare(b.dueDate)
}

export function TasksPage({
  tasks,
  fixedStatus,
  eyebrow = 'WORKSPACE / TAREFAS',
  title = 'Minhas tarefas',
  subtitle = 'Organize, acompanhe e conclua o seu trabalho.',
  onNewTask,
  onComplete,
  onEdit,
  onDelete,
}: TasksPageProps) {
  const [search, setSearch] = useState('')
  const [filter, setFilter] = useState<'all' | TaskStatus>('all')
  const [sort, setSort] = useState<SortMode>('recent')

  const baseTasks = useMemo(
    () => (fixedStatus ? tasks.filter((task) => task.status === fixedStatus) : tasks),
    [tasks, fixedStatus],
  )

  const filteredTasks = useMemo(() => {
    const term = search.trim().toLowerCase()
    const result = baseTasks.filter(
      (task) =>
        (filter === 'all' || task.status === filter) &&
        `${task.title} ${task.description} ${task.tag}`.toLowerCase().includes(term),
    )
    return sort === 'dueDate' ? [...result].sort(byDueDate) : result
  }, [baseTasks, filter, search, sort])

  return (
    <div className="page-content">
      <header className="page-header tasks-header">
        <div>
          <p className="eyebrow">{eyebrow}</p>
          <h1>{title}</h1>
          <p className="page-subtitle">{subtitle}</p>
        </div>
        <button className="button primary" onClick={onNewTask}>
          <Icon name="plus" size={17} />
          Nova tarefa
        </button>
      </header>

      <section className="section-panel tasks-panel">
        <div className="tasks-toolbar">
          <div className="search-box">
            <Icon name="search" size={18} />
            <input
              value={search}
              onChange={(event) => setSearch(event.target.value)}
              placeholder="Buscar tarefas..."
              aria-label="Buscar tarefas"
            />
          </div>

          {!fixedStatus && (
            <div className="filter-tabs">
              <button className={filter === 'all' ? 'selected' : ''} onClick={() => setFilter('all')}>
                Todas <span>{tasks.length}</span>
              </button>
              {statusOrder.map((status) => (
                <button key={status} className={filter === status ? 'selected' : ''} onClick={() => setFilter(status)}>
                  {statusLabels[status]} <span>{tasks.filter((task) => task.status === status).length}</span>
                </button>
              ))}
            </div>
          )}

          <button
            className="filter-button"
            onClick={() => setSort(sort === 'recent' ? 'dueDate' : 'recent')}
            title="Alterar ordenação"
          >
            <Icon name="filter" size={16} />
            {sort === 'recent' ? 'Mais recentes' : 'Por prazo'}
          </button>
        </div>

        <div className="table-wrap">
          <table>
            <thead>
              <tr>
                <th>Tarefa</th>
                <th>Status</th>
                <th>Data de entrega</th>
                <th>Tag</th>
                <th>
                  <span className="sr-only">Ações</span>
                </th>
              </tr>
            </thead>
            <tbody>
              {filteredTasks.map((task) => (
                <tr key={task.id}>
                  <td>
                    <div className="table-task">
                      <button
                        className={`task-check ${task.status === 'completed' ? 'done' : ''}`}
                        onClick={() => onComplete(task)}
                        aria-label={task.status === 'completed' ? `Reabrir ${task.title}` : `Concluir ${task.title}`}
                      >
                        <Icon name="check" size={14} />
                      </button>
                      <div>
                        <strong className={task.status === 'completed' ? 'completed-title' : ''}>{task.title}</strong>
                        <span>{task.description || 'Sem descrição'}</span>
                      </div>
                    </div>
                  </td>
                  <td>
                    <TaskStatusBadge status={task.status} />
                  </td>
                  <td>
                    <span
                      className={`date-cell ${task.status !== 'completed' && isOverdue(task.dueDate) ? 'overdue' : ''}`}
                    >
                      {formatDueDate(task.dueDate)}
                    </span>
                  </td>
                  <td>
                    <span className="tag">{task.tag}</span>
                  </td>
                  <td>
                    <div className="row-actions">
                      <button className="icon-button" aria-label={`Editar ${task.title}`} onClick={() => onEdit(task)}>
                        <Icon name="edit" size={16} />
                      </button>
                      <button className="icon-button" aria-label={`Excluir ${task.title}`} onClick={() => onDelete(task)}>
                        <Icon name="trash" size={16} />
                      </button>
                    </div>
                  </td>
                </tr>
              ))}
              {filteredTasks.length === 0 && (
                <tr>
                  <td colSpan={5} className="empty-state">
                    Nenhuma tarefa encontrada.
                  </td>
                </tr>
              )}
            </tbody>
          </table>
        </div>

        <footer className="table-footer">
          Mostrando <strong>{filteredTasks.length}</strong> de <strong>{baseTasks.length}</strong> tarefas
        </footer>
      </section>
    </div>
  )
}
