import { useEffect, useState } from 'react'
import type { FormEvent } from 'react'
import { statusLabels, statusOrder } from '../types'
import type { Task, TaskInput, TaskStatus } from '../types'
import { Icon } from './Icon'

type TaskModalProps = {
  task: Task | null // null = nova tarefa; preenchido = editar
  onClose: () => void
  onSave: (task: TaskInput) => Promise<void>
}

export function TaskModal({ task, onClose, onSave }: TaskModalProps) {
  const [title, setTitle] = useState(task?.title ?? '')
  const [description, setDescription] = useState(task?.description ?? '')
  const [status, setStatus] = useState<TaskStatus>(task?.status ?? 'pending')
  const [dueDate, setDueDate] = useState(task?.dueDate ?? '')
  const [tag, setTag] = useState(task?.tag ?? '')
  const [saving, setSaving] = useState(false)
  const [error, setError] = useState<string | null>(null)

  // Fecha o modal com a tecla Esc
  useEffect(() => {
    const onKey = (event: KeyboardEvent) => event.key === 'Escape' && onClose()
    window.addEventListener('keydown', onKey)
    return () => window.removeEventListener('keydown', onKey)
  }, [onClose])

  async function handleSubmit(event: FormEvent) {
    event.preventDefault()
    if (!title.trim()) return
    setSaving(true)
    setError(null)
    try {
      await onSave({
        title: title.trim(),
        description: description.trim(),
        status,
        dueDate: dueDate || null,
        tag: tag.trim() || 'Geral',
      })
    } catch (err) {
      setError((err as Error).message)
      setSaving(false)
    }
  }

  return (
    <div className="modal-backdrop" onMouseDown={onClose}>
      <div className="modal" role="dialog" aria-modal="true" onMouseDown={(event) => event.stopPropagation()}>
        <div className="modal-header">
          <div>
            <span className="modal-kicker">{task ? 'EDITAR TAREFA' : 'NOVA TAREFA'}</span>
            <h2>{task ? 'Atualize os dados da tarefa' : 'Adicione uma nova tarefa'}</h2>
          </div>
          <button className="icon-button" onClick={onClose} aria-label="Fechar modal">
            <Icon name="close" />
          </button>
        </div>

        <form onSubmit={handleSubmit}>
          <label>
            Título
            <input
              autoFocus
              value={title}
              onChange={(event) => setTitle(event.target.value)}
              placeholder="Ex: Preparar apresentação"
              maxLength={120}
              required
            />
          </label>
          <label>
            Descrição
            <textarea
              value={description}
              onChange={(event) => setDescription(event.target.value)}
              placeholder="Adicione mais detalhes sobre esta tarefa..."
              rows={3}
            />
          </label>
          <div className="form-row">
            <label>
              Status
              <select value={status} onChange={(event) => setStatus(event.target.value as TaskStatus)}>
                {statusOrder.map((key) => (
                  <option key={key} value={key}>
                    {statusLabels[key]}
                  </option>
                ))}
              </select>
            </label>
            <label>
              Data de entrega
              <input type="date" value={dueDate} onChange={(event) => setDueDate(event.target.value)} />
            </label>
          </div>
          <label>
            Tag
            <input
              value={tag}
              onChange={(event) => setTag(event.target.value)}
              placeholder="Ex: Trabalho, Estudos, Pessoal"
              maxLength={30}
            />
          </label>

          {error && (
            <p className="form-error" role="alert">
              {error}
            </p>
          )}

          <div className="modal-actions">
            <button type="button" className="button secondary" onClick={onClose}>
              Cancelar
            </button>
            <button type="submit" className="button primary" disabled={saving}>
              <Icon name="check" size={16} />
              {saving ? 'Salvando…' : task ? 'Salvar alterações' : 'Salvar tarefa'}
            </button>
          </div>
        </form>
      </div>
    </div>
  )
}
