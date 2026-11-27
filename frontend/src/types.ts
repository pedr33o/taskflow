export type TaskStatus = 'pending' | 'in-progress' | 'completed'

// Formato da tarefa que vem da API (backend-csharp/Models/TaskItem.cs)
export type Task = {
  id: number
  title: string
  description: string
  status: TaskStatus
  dueDate: string | null // data no formato ISO: "2026-11-25"
  tag: string
  createdAt: string
}

// O que o frontend envia para criar ou editar (id e createdAt quem define é o servidor)
export type TaskInput = Omit<Task, 'id' | 'createdAt'>

// Usuário logado (backend-csharp/Models/AppUser.cs -> UserDto)
export type User = {
  name: string
  email: string
}

export const statusLabels: Record<TaskStatus, string> = {
  pending: 'Pendente',
  'in-progress': 'Em andamento',
  completed: 'Concluída',
}

export const statusOrder: TaskStatus[] = ['pending', 'in-progress', 'completed']
