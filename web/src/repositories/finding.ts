export type Feedback = { helpful: boolean; reason: string | null }

export type Finding = {
  id: string
  path: string
  line: number
  lineText: string
  category: string
  severity: 'high' | 'medium' | 'low'
  message: string
  suggestion: string | null
  feedback: Feedback | null
}

const order = ['high', 'medium', 'low']

export function bySeverity(first: Finding, second: Finding): number {
  return order.indexOf(first.severity) - order.indexOf(second.severity)
}
