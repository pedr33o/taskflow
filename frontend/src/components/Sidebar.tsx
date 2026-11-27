import type { Page } from '../App'
import type { User } from '../types'
import { initials } from '../utils'
import { Icon } from './Icon'

type SidebarProps = {
  activePage: Page
  openCount: number
  completedCount: number
  user: User
  onNavigate: (page: Page) => void
  onLogout: () => void
  onClose: () => void
}

export function Sidebar({ activePage, openCount, completedCount, user, onNavigate, onLogout, onClose }: SidebarProps) {
  const navigation = [
    { label: 'Dashboard', icon: 'dashboard' as const, page: 'dashboard' as const, count: null },
    { label: 'Minhas tarefas', icon: 'tasks' as const, page: 'tasks' as const, count: openCount },
    { label: 'Tarefas concluídas', icon: 'checkCircle' as const, page: 'completed' as const, count: completedCount },
  ]

  return (
    <aside className="sidebar">
      <div className="brand-row">
        <div className="brand-mark">
          <span>t</span>
        </div>
        <span className="brand-name">
          Task<span>Flow</span>
        </span>
        <button className="icon-button mobile-close" onClick={onClose} aria-label="Fechar menu">
          <Icon name="close" />
        </button>
      </div>

      <div className="workspace-switcher">
        <div className="workspace-avatar">{initials(user.name)}</div>
        <div>
          <strong>Área pessoal</strong>
          <span>Workspace</span>
        </div>
      </div>

      <nav className="side-nav" aria-label="Navegação principal">
        <span className="nav-label">Menu principal</span>
        {navigation.map((item) => (
          <button
            key={item.page}
            className={`nav-item ${activePage === item.page ? 'active' : ''}`}
            onClick={() => onNavigate(item.page)}
          >
            <Icon name={item.icon} />
            {item.label}
            {item.count !== null && item.count > 0 && <span className="nav-count">{item.count}</span>}
          </button>
        ))}
      </nav>

      <div className="sidebar-bottom">
        <button
          className={`nav-item ${activePage === 'settings' ? 'active' : ''}`}
          onClick={() => onNavigate('settings')}
        >
          <Icon name="settings" />
          Configurações
        </button>
        <div className="sidebar-profile">
          <div className="avatar">{initials(user.name)}</div>
          <div>
            <strong>{user.name}</strong>
            <span>{user.email}</span>
          </div>
          <button className="icon-button" onClick={onLogout} aria-label="Sair da conta" title="Sair">
            <Icon name="logout" size={16} />
          </button>
        </div>
      </div>
    </aside>
  )
}
