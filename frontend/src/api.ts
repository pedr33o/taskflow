import type { Task, TaskInput, User } from './types'

// Erro da API. "field" diz qual regra falhou (ex.: "emailNotConfirmed", "code", "password")
export class ApiError extends Error {
  field: string | null
  constructor(message: string, field: string | null = null) {
    super(message)
    this.name = 'ApiError'
    this.field = field
  }
}

// Erro especial para "não está logado" (sessão expirou ou nunca entrou)
export class UnauthorizedError extends Error {
  constructor() {
    super('Sua sessão expirou. Entre novamente.')
    this.name = 'UnauthorizedError'
  }
}

// Frontend e backend ficam no mesmo endereço, então os caminhos começam direto com /api.
// O navegador envia o cookie de login automaticamente.
async function request<T>(path: string, options: RequestInit = {}): Promise<T> {
  let response: Response
  try {
    response = await fetch(path, {
      ...options,
      credentials: 'same-origin',
      headers: { 'Content-Type': 'application/json', ...options.headers },
    })
  } catch {
    throw new ApiError('Não foi possível conectar ao servidor. Verifique sua internet ou se o backend está rodando.')
  }

  if (response.status === 401) throw new UnauthorizedError()

  if (!response.ok) {
    // Erros do backend vêm no formato { errors: { campo: ["mensagem"] } }
    const body = await response.json().catch(() => null)
    const [field, messages] = body?.errors ? (Object.entries(body.errors)[0] as [string, string[]]) : [null, null]
    throw new ApiError(messages?.[0] ?? `Erro ${response.status} ao falar com o servidor.`, field)
  }

  // 204 No Content não tem corpo
  return (response.status === 204 ? undefined : await response.json()) as T
}

const post = (body: unknown): RequestInit => ({ method: 'POST', body: JSON.stringify(body) })

export const api = {
  // Conta
  me: () => request<User>('/api/auth/me'),
  register: (name: string, email: string, password: string) =>
    request<{ needsConfirmation: boolean; email: string }>('/api/auth/register', post({ name, email, password })),
  confirmEmail: (email: string, code: string) => request<User>('/api/auth/confirm-email', post({ email, code })),
  resendCode: (email: string) => request<void>('/api/auth/resend-code', post({ email })),
  login: (email: string, password: string) => request<User>('/api/auth/login', post({ email, password })),
  forgotPassword: (email: string) => request<void>('/api/auth/forgot-password', post({ email })),
  resetPassword: (email: string, code: string, newPassword: string) =>
    request<User>('/api/auth/reset-password', post({ email, code, newPassword })),
  logout: () => request<void>('/api/auth/logout', { method: 'POST' }),
  updateProfile: (name: string) =>
    request<User>('/api/auth/me', { method: 'PUT', body: JSON.stringify({ name }) }),
  changePassword: (currentPassword: string, newPassword: string) =>
    request<void>('/api/auth/me/password', post({ currentPassword, newPassword })),
  deleteAccount: (password: string) => request<void>('/api/auth/me/delete', post({ password })),
  exportUrl: '/api/auth/me/export',

  // Tarefas
  listTasks: () => request<Task[]>('/api/tasks'),
  createTask: (task: TaskInput) => request<Task>('/api/tasks', post(task)),
  updateTask: (id: number, task: TaskInput) =>
    request<Task>(`/api/tasks/${id}`, { method: 'PUT', body: JSON.stringify(task) }),
  deleteTask: (id: number) => request<void>(`/api/tasks/${id}`, { method: 'DELETE' }),
}
