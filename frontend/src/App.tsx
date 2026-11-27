import { useEffect, useRef, useState } from 'react'
import { api, UnauthorizedError } from './api'
import { Icon } from './components/Icon'
import { Sidebar } from './components/Sidebar'
import { TaskModal } from './components/TaskModal'
import { AuthPage } from './pages/AuthPage'
import { DashboardPage } from './pages/DashboardPage'
import { SettingsPage } from './pages/SettingsPage'
import { TasksPage } from './pages/TasksPage'
import type { Task, TaskInput, TaskStatus, User } from './types'
import { initials } from './utils'
import './App.css'

export type Page = 'dashboard' | 'tasks' | 'completed' | 'settings'

function App() {
  // undefined = ainda verificando se está logado; null = não está logado
  const [user, setUser] = useState<User | null | undefined>(undefined)
  const [activePage, setActivePage] = useState<Page>('dashboard')
  const [tasks, setTasks] = useState<Task[]>([])
  const [loading, setLoading] = useState(false)
  const [error, setError] = useState<string | null>(null)
  const [modal, setModal] = useState<{ open: boolean; task: Task | null }>({ open: false, task: null })
  const [mobileMenuOpen, setMobileMenuOpen] = useState(false)

  // Guarda o status anterior de cada tarefa concluída, para desmarcar e voltar ao status certo
  const previousStatus = useRef(new Map<number, TaskStatus>())

  // Volta para a tela de login (sessão expirou, saiu ou excluiu a conta)
  function endSession() {
    setUser(null)
    setTasks([])
    setError(null)
    setActivePage('dashboard')
    previousStatus.current.clear()
  }

  // Trata erros da API: sessão expirada leva ao login; o resto aparece no aviso vermelho
  function handleError(err: unknown) {
    if (err instanceof UnauthorizedError) endSession()
    else setError((err as Error).message)
  }

  async function loadTasks() {
    setLoading(true)
    setError(null)
    try {
      setTasks(await api.listTasks())
    } catch (err) {
      handleError(err)
    } finally {
      setLoading(false)
    }
  }

  function startSession(loggedUser: User) {
    setUser(loggedUser)
    void loadTasks()
  }

  // Ao abrir o app, pergunta ao servidor se já existe alguém logado (cookie salvo)
  useEffect(() => {
    let cancelled = false
    api
      .me()
      .then((me) => !cancelled && startSession(me))
      .catch(() => !cancelled && setUser(null))
    return () => {
      cancelled = true
    }
    // eslint-disable-next-line react-hooks/exhaustive-deps
  }, [])

  async function logout() {
    try {
      await api.logout()
    } finally {
      endSession()
    }
  }

  async function updateName(name: string) {
    setUser(await api.updateProfile(name))
  }

  async function deleteAccount(password: string) {
    await api.deleteAccount(password)
    endSession()
  }

  function navigate(page: Page) {
    setActivePage(page)
    setMobileMenuOpen(false)
  }

  function toInput(task: Task): TaskInput {
    return { title: task.title, description: task.description, status: task.status, dueDate: task.dueDate, tag: task.tag }
  }

  async function saveTask(input: TaskInput) {
    const editing = modal.task
    try {
      const saved = editing ? await api.updateTask(editing.id, input) : await api.createTask(input)
      setTasks((current) =>
        editing ? current.map((task) => (task.id === saved.id ? saved : task)) : [saved, ...current],
      )
      setModal({ open: false, task: null })
    } catch (err) {
      if (err instanceof UnauthorizedError) {
        setModal({ open: false, task: null })
        endSession()
        return
      }
      throw err // o modal mostra a mensagem de erro
    }
  }

  async function toggleComplete(task: Task) {
    let nextStatus: TaskStatus
    if (task.status === 'completed') {
      nextStatus = previousStatus.current.get(task.id) ?? 'pending'
      previousStatus.current.delete(task.id)
    } else {
      previousStatus.current.set(task.id, task.status)
      nextStatus = 'completed'
    }

    // Atualiza a tela na hora e desfaz se a API falhar
    setTasks((current) => current.map((t) => (t.id === task.id ? { ...t, status: nextStatus } : t)))
    try {
      await api.updateTask(task.id, { ...toInput(task), status: nextStatus })
    } catch (err) {
      setTasks((current) => current.map((t) => (t.id === task.id ? task : t)))
      handleError(err)
    }
  }

  async function deleteTask(task: Task) {
    if (!window.confirm(`Excluir a tarefa "${task.title}"? Isso não pode ser desfeito.`)) return
    try {
      await api.deleteTask(task.id)
      setTasks((current) => current.filter((t) => t.id !== task.id))
    } catch (err) {
      handleError(err)
    }
  }

  // Verificando a sessão
  if (user === undefined) {
    return <div className="auth-page"><div className="notice">Carregando…</div></div>
  }

  // Ninguém logado: mostra a tela de login/cadastro
  if (user === null) {
    return <AuthPage onAuthenticated={startSession} />
  }

  const openNewTask = () => setModal({ open: true, task: null })
  const openEditTask = (task: Task) => setModal({ open: true, task })
  const taskActions = { onNewTask: openNewTask, onComplete: toggleComplete, onEdit: openEditTask, onDelete: deleteTask }

  function renderPage(currentUser: User) {
    switch (activePage) {
      case 'dashboard':
        return <DashboardPage tasks={tasks} userName={currentUser.name} onNavigate={navigate} {...taskActions} />
      case 'tasks':
        return <TasksPage tasks={tasks} {...taskActions} />
      case 'completed':
        return (
          <TasksPage
            tasks={tasks}
            fixedStatus="completed"
            eyebrow="WORKSPACE / CONCLUÍDAS"
            title="Tarefas concluídas"
            subtitle="Tudo o que você já terminou."
            {...taskActions}
          />
        )
      case 'settings':
        return (
          <SettingsPage user={currentUser} onSaveName={updateName} onLogout={logout} onDeleteAccount={deleteAccount} />
        )
    }
  }

  return (
    <div className="app-shell">
      <div className={`mobile-overlay ${mobileMenuOpen ? 'visible' : ''}`} onClick={() => setMobileMenuOpen(false)} />
      <div className={mobileMenuOpen ? 'sidebar-holder open' : 'sidebar-holder'}>
        <Sidebar
          activePage={activePage}
          openCount={tasks.filter((task) => task.status !== 'completed').length}
          completedCount={tasks.filter((task) => task.status === 'completed').length}
          user={user}
          onNavigate={navigate}
          onLogout={logout}
          onClose={() => setMobileMenuOpen(false)}
        />
      </div>

      <main className="main-area">
        <header className="mobile-header">
          <button className="icon-button" onClick={() => setMobileMenuOpen(true)} aria-label="Abrir menu">
            <Icon name="menu" />
          </button>
          <span className="brand-name">
            Task<span>Flow</span>
          </span>
          <div className="avatar">{initials(user.name)}</div>
        </header>

        {error && (
          <div className="notice error" role="alert">
            <span>{error}</span>
            <button className="text-button" onClick={() => void loadTasks()}>
              Tentar de novo
            </button>
            <button className="icon-button" onClick={() => setError(null)} aria-label="Fechar aviso">
              <Icon name="close" size={15} />
            </button>
          </div>
        )}
        {loading && activePage !== 'settings' && <div className="notice">Carregando tarefas…</div>}

        {renderPage(user)}
      </main>

      {modal.open && (
        <TaskModal task={modal.task} onClose={() => setModal({ open: false, task: null })} onSave={saveTask} />
      )}
    </div>
  )
}

export default App
