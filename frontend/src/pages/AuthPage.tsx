import { useEffect, useState } from 'react'
import type { FormEvent } from 'react'
import { api, ApiError } from '../api'
import { Icon } from '../components/Icon'
import { PrivacyModal } from '../components/PrivacyModal'
import type { User } from '../types'

type AuthPageProps = {
  onAuthenticated: (user: User) => void
}

// login: entrar | register: criar conta | confirm: digitar o código do e-mail
// forgot: pedir código para trocar a senha | reset: digitar código + senha nova
type Mode = 'login' | 'register' | 'confirm' | 'forgot' | 'reset'

const titles: Record<Mode, { title: string; subtitle: string }> = {
  login: { title: 'Bem-vindo de volta', subtitle: 'Entre para ver suas tarefas.' },
  register: { title: 'Crie sua conta', subtitle: 'Organize suas tarefas em um só lugar.' },
  confirm: { title: 'Confirme seu e-mail', subtitle: 'Digite o código de 6 dígitos que enviamos para você.' },
  forgot: { title: 'Esqueceu a senha?', subtitle: 'Informe seu e-mail e enviaremos um código para criar uma nova.' },
  reset: { title: 'Crie uma nova senha', subtitle: 'Digite o código que enviamos e escolha a nova senha.' },
}

const RESEND_COOLDOWN = 30 // segundos entre um reenvio e outro

export function AuthPage({ onAuthenticated }: AuthPageProps) {
  const [mode, setMode] = useState<Mode>('login')
  const [name, setName] = useState('')
  const [email, setEmail] = useState('')
  const [password, setPassword] = useState('')
  const [code, setCode] = useState('')
  const [accepted, setAccepted] = useState(false)
  const [showPrivacy, setShowPrivacy] = useState(false)
  const [error, setError] = useState<string | null>(null)
  const [info, setInfo] = useState<string | null>(null)
  const [sending, setSending] = useState(false)
  const [cooldown, setCooldown] = useState(0)

  // Contagem regressiva do botão "Reenviar código"
  useEffect(() => {
    if (cooldown <= 0) return
    const timer = window.setTimeout(() => setCooldown((value) => value - 1), 1000)
    return () => window.clearTimeout(timer)
  }, [cooldown])

  function goTo(next: Mode, message: string | null = null) {
    setMode(next)
    setError(null)
    setInfo(message)
    setCode('')
    if (next === 'reset' || next === 'register') setPassword('')
    if (next === 'confirm' || next === 'reset') setCooldown(RESEND_COOLDOWN)
  }

  async function handleSubmit(event: FormEvent) {
    event.preventDefault()
    setSending(true)
    setError(null)
    setInfo(null)
    try {
      switch (mode) {
        case 'login':
          onAuthenticated(await api.login(email, password))
          return
        case 'register':
          await api.register(name, email, password)
          goTo('confirm', `Enviamos um código para ${email}. Confira também a caixa de spam.`)
          break
        case 'confirm':
          onAuthenticated(await api.confirmEmail(email, code))
          return
        case 'forgot':
          await api.forgotPassword(email)
          goTo('reset', `Se existir uma conta com ${email}, você vai receber um código em instantes.`)
          break
        case 'reset':
          onAuthenticated(await api.resetPassword(email, code, password))
          return
      }
    } catch (err) {
      // Tentou entrar com uma conta ainda não confirmada: vai para a tela do código
      if (err instanceof ApiError && err.field === 'emailNotConfirmed') {
        goTo('confirm', err.message)
      } else {
        setError((err as Error).message)
      }
    }
    setSending(false)
  }

  async function resend() {
    setError(null)
    try {
      if (mode === 'confirm') await api.resendCode(email)
      else await api.forgotPassword(email)
      setInfo('Enviamos um novo código. Confira também a caixa de spam.')
      setCooldown(RESEND_COOLDOWN)
    } catch (err) {
      setError((err as Error).message)
    }
  }

  const { title, subtitle } = titles[mode]
  const askName = mode === 'register'
  const askEmail = mode === 'login' || mode === 'register' || mode === 'forgot'
  const askPassword = mode === 'login' || mode === 'register' || mode === 'reset'
  const askCode = mode === 'confirm' || mode === 'reset'
  const isNewPassword = mode === 'register' || mode === 'reset'

  const submitLabel: Record<Mode, string> = {
    login: 'Entrar',
    register: 'Criar conta',
    confirm: 'Confirmar e entrar',
    forgot: 'Enviar código',
    reset: 'Salvar nova senha',
  }

  return (
    <div className="auth-page">
      <div className="auth-card">
        <div className="brand-row auth-brand">
          <div className="brand-mark">
            <span>t</span>
          </div>
          <span className="brand-name">
            Task<span>Flow</span>
          </span>
        </div>

        <h1>{title}</h1>
        <p className="auth-subtitle">{subtitle}</p>

        {info && <p className="form-info">{info}</p>}

        <form onSubmit={handleSubmit}>
          {askName && (
            <label>
              Nome
              <input
                value={name}
                onChange={(event) => setName(event.target.value)}
                placeholder="Como quer ser chamado?"
                autoComplete="name"
                maxLength={40}
                required
              />
            </label>
          )}
          {askEmail && (
            <label>
              E-mail
              <input
                type="email"
                value={email}
                onChange={(event) => setEmail(event.target.value)}
                placeholder="voce@email.com"
                autoComplete="email"
                required
              />
            </label>
          )}
          {askCode && (
            <label>
              Código
              <input
                className="code-input"
                value={code}
                onChange={(event) => setCode(event.target.value.replace(/\D/g, '').slice(0, 6))}
                placeholder="000000"
                inputMode="numeric"
                autoComplete="one-time-code"
                pattern="\d{6}"
                title="Digite os 6 números do código"
                autoFocus
                required
              />
            </label>
          )}
          {askPassword && (
            <label>
              {mode === 'reset' ? 'Nova senha' : 'Senha'}
              <input
                type="password"
                value={password}
                onChange={(event) => setPassword(event.target.value)}
                placeholder={isNewPassword ? 'Mínimo 8 caracteres, com letra e número' : 'Sua senha'}
                autoComplete={isNewPassword ? 'new-password' : 'current-password'}
                minLength={isNewPassword ? 8 : undefined}
                required
              />
            </label>
          )}

          {mode === 'login' && (
            <button type="button" className="link-button forgot-link" onClick={() => goTo('forgot')}>
              Esqueci minha senha
            </button>
          )}

          {mode === 'register' && (
            <label className="consent">
              <input type="checkbox" checked={accepted} onChange={(event) => setAccepted(event.target.checked)} required />
              <span>
                Li e concordo com a{' '}
                <button type="button" className="link-button" onClick={() => setShowPrivacy(true)}>
                  Política de Privacidade
                </button>
              </span>
            </label>
          )}

          {error && (
            <p className="form-error" role="alert">
              {error}
            </p>
          )}

          <button type="submit" className="button primary auth-submit" disabled={sending}>
            <Icon name={mode === 'register' ? 'plus' : 'arrow'} size={16} />
            {sending ? 'Aguarde…' : submitLabel[mode]}
          </button>
        </form>

        {askCode && (
          <p className="auth-switch">
            Não recebeu?{' '}
            <button type="button" className="link-button" onClick={() => void resend()} disabled={cooldown > 0}>
              {cooldown > 0 ? `Reenviar código em ${cooldown}s` : 'Reenviar código'}
            </button>
          </p>
        )}

        <p className="auth-switch">
          {mode === 'login' && (
            <>
              Ainda não tem conta?{' '}
              <button type="button" className="link-button" onClick={() => goTo('register')}>
                Criar conta
              </button>
            </>
          )}
          {mode === 'register' && (
            <>
              Já tem uma conta?{' '}
              <button type="button" className="link-button" onClick={() => goTo('login')}>
                Entrar
              </button>
            </>
          )}
          {(mode === 'confirm' || mode === 'forgot' || mode === 'reset') && (
            <button type="button" className="link-button" onClick={() => goTo('login')}>
              ← Voltar para o login
            </button>
          )}
        </p>

        <p className="auth-footer">
          <button type="button" className="link-button" onClick={() => setShowPrivacy(true)}>
            Privacidade
          </button>
        </p>
      </div>

      {showPrivacy && <PrivacyModal onClose={() => setShowPrivacy(false)} />}
    </div>
  )
}
