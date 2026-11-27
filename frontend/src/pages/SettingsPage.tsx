import { useState } from 'react'
import type { FormEvent } from 'react'
import { api } from '../api'
import { Icon } from '../components/Icon'
import { PrivacyModal } from '../components/PrivacyModal'
import type { User } from '../types'

type SettingsPageProps = {
  user: User
  onSaveName: (name: string) => Promise<void>
  onLogout: () => void
  onDeleteAccount: (password: string) => Promise<void>
}

type Status = { type: 'saved' | 'error'; text: string } | null

function StatusText({ status }: { status: Status }) {
  if (!status) return null
  return <span className={status.type === 'saved' ? 'settings-saved' : 'settings-error'}>{status.text}</span>
}

export function SettingsPage({ user, onSaveName, onLogout, onDeleteAccount }: SettingsPageProps) {
  const [name, setName] = useState(user.name)
  const [nameStatus, setNameStatus] = useState<Status>(null)

  const [currentPassword, setCurrentPassword] = useState('')
  const [newPassword, setNewPassword] = useState('')
  const [passwordStatus, setPasswordStatus] = useState<Status>(null)

  const [deleteOpen, setDeleteOpen] = useState(false)
  const [deletePassword, setDeletePassword] = useState('')
  const [deleteStatus, setDeleteStatus] = useState<Status>(null)

  const [showPrivacy, setShowPrivacy] = useState(false)
  const [busy, setBusy] = useState(false)

  // Roda uma ação mostrando "salvo" ou o erro ao lado do botão
  async function run(action: () => Promise<void>, setStatus: (s: Status) => void, okText: string) {
    setBusy(true)
    setStatus(null)
    try {
      await action()
      setStatus({ type: 'saved', text: okText })
      return true
    } catch (err) {
      setStatus({ type: 'error', text: (err as Error).message })
      return false
    } finally {
      setBusy(false)
    }
  }

  function saveName(event: FormEvent) {
    event.preventDefault()
    void run(() => onSaveName(name), setNameStatus, 'Salvo!')
  }

  async function changePassword(event: FormEvent) {
    event.preventDefault()
    const ok = await run(() => api.changePassword(currentPassword, newPassword), setPasswordStatus, 'Senha alterada!')
    if (ok) {
      setCurrentPassword('')
      setNewPassword('')
    }
  }

  function deleteAccount(event: FormEvent) {
    event.preventDefault()
    void run(() => onDeleteAccount(deletePassword), setDeleteStatus, '')
  }

  return (
    <div className="page-content">
      <header className="page-header">
        <div>
          <p className="eyebrow">WORKSPACE / CONFIGURAÇÕES</p>
          <h1>Configurações</h1>
          <p className="page-subtitle">Gerencie sua conta e seus dados.</p>
        </div>
      </header>

      <section className="section-panel settings-panel">
        <h2 className="settings-title">Perfil</h2>
        <form onSubmit={saveName}>
          <label>
            Seu nome
            <input
              value={name}
              onChange={(event) => {
                setName(event.target.value)
                setNameStatus(null)
              }}
              maxLength={40}
              required
            />
          </label>
          <p className="settings-hint">
            E-mail da conta: <strong>{user.email}</strong>
          </p>
          <button type="submit" className="button primary" disabled={busy}>
            <Icon name="check" size={16} />
            Salvar
          </button>
          <StatusText status={nameStatus} />
        </form>
      </section>

      <section className="section-panel settings-panel">
        <h2 className="settings-title">Trocar senha</h2>
        <form onSubmit={(event) => void changePassword(event)}>
          <label>
            Senha atual
            <input
              type="password"
              value={currentPassword}
              onChange={(event) => setCurrentPassword(event.target.value)}
              autoComplete="current-password"
              required
            />
          </label>
          <label className="settings-field">
            Nova senha
            <input
              type="password"
              value={newPassword}
              onChange={(event) => setNewPassword(event.target.value)}
              placeholder="Mínimo 8 caracteres, com letra e número"
              autoComplete="new-password"
              minLength={8}
              required
            />
          </label>
          <button type="submit" className="button primary" disabled={busy}>
            <Icon name="check" size={16} />
            Trocar senha
          </button>
          <StatusText status={passwordStatus} />
        </form>
      </section>

      <section className="section-panel settings-panel">
        <h2 className="settings-title">Seus dados</h2>
        <p className="settings-hint">
          Baixe uma cópia de tudo o que o TaskFlow guarda sobre você (conta e tarefas), em formato JSON.
        </p>
        <div className="settings-actions">
          <a className="button secondary" href={api.exportUrl} download>
            Baixar meus dados
          </a>
          <button className="button secondary" onClick={() => setShowPrivacy(true)}>
            Política de Privacidade
          </button>
        </div>
      </section>

      <section className="section-panel settings-panel">
        <h2 className="settings-title">Sessão</h2>
        <div className="settings-actions">
          <button className="button secondary" onClick={onLogout}>
            <Icon name="logout" size={15} />
            Sair da conta
          </button>
          {!deleteOpen && (
            <button className="button danger" onClick={() => setDeleteOpen(true)}>
              <Icon name="trash" size={15} />
              Excluir conta
            </button>
          )}
        </div>

        {deleteOpen && (
          <form className="danger-zone" onSubmit={deleteAccount}>
            <p>
              <strong>Atenção:</strong> sua conta e todas as suas tarefas serão apagadas para sempre. Isso não pode ser
              desfeito. Digite sua senha para confirmar.
            </p>
            <label>
              Senha
              <input
                type="password"
                value={deletePassword}
                onChange={(event) => setDeletePassword(event.target.value)}
                autoComplete="current-password"
                required
              />
            </label>
            <div className="settings-actions">
              <button type="button" className="button secondary" onClick={() => setDeleteOpen(false)}>
                Cancelar
              </button>
              <button type="submit" className="button danger" disabled={busy}>
                <Icon name="trash" size={15} />
                Excluir definitivamente
              </button>
            </div>
            <StatusText status={deleteStatus} />
          </form>
        )}
      </section>

      {showPrivacy && <PrivacyModal onClose={() => setShowPrivacy(false)} />}
    </div>
  )
}
