// Converte "2026-11-25" em Date sem problema de fuso horário
function parseIsoDate(iso: string) {
  const [year, month, day] = iso.split('-').map(Number)
  return new Date(year, month - 1, day)
}

function startOfToday() {
  const now = new Date()
  return new Date(now.getFullYear(), now.getMonth(), now.getDate())
}

const DAY_MS = 24 * 60 * 60 * 1000

// Mostra a data de entrega de um jeito amigável: "Hoje", "Amanhã", "25 de nov. de 2026"...
export function formatDueDate(iso: string | null) {
  if (!iso) return 'Sem prazo'
  const days = Math.round((parseIsoDate(iso).getTime() - startOfToday().getTime()) / DAY_MS)
  if (days === 0) return 'Hoje'
  if (days === 1) return 'Amanhã'
  if (days === -1) return 'Ontem'
  return parseIsoDate(iso).toLocaleDateString('pt-BR', { day: '2-digit', month: 'short', year: 'numeric' })
}

export function isOverdue(iso: string | null) {
  return iso !== null && parseIsoDate(iso) < startOfToday()
}

export function initials(name: string) {
  const parts = name.trim().split(/\s+/).filter(Boolean)
  if (parts.length === 0) return '?'
  return ((parts[0][0] ?? '') + (parts.length > 1 ? parts[parts.length - 1][0] : '')).toUpperCase()
}

export function greeting(date = new Date()) {
  const hour = date.getHours()
  if (hour < 12) return 'Bom dia'
  if (hour < 18) return 'Boa tarde'
  return 'Boa noite'
}

export function percent(part: number, total: number) {
  return total === 0 ? 0 : Math.round((part / total) * 100)
}
