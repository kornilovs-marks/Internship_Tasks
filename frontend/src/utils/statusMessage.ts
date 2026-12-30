export type StatusTone = 'success' | 'danger'

export function showStatus(element: HTMLElement, text: string | null, tone: StatusTone = 'danger'): void {
  element.textContent = text ?? ''
  element.classList.toggle('d-none', text === null)
  element.classList.toggle('fg-success', tone === 'success')
  element.classList.toggle('fg-danger', tone === 'danger')
}
