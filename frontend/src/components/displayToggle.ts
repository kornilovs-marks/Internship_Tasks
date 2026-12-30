import type { AnimalDisplay } from './board.ts'

const StorageKey = 'savanna.animalDisplay'

interface DisplayToggleElements {
  toggle: HTMLInputElement
  mode: HTMLElement
}

// Manages the display toggle for animals, allowing switching between letters and emojis
export class DisplayToggle {
  private readonly elements: DisplayToggleElements
  private readonly onChange: (display: AnimalDisplay) => void

  constructor(elements: DisplayToggleElements, onChange: (display: AnimalDisplay) => void) {
    this.elements = elements
    this.onChange = onChange

    elements.toggle.addEventListener('change', () => this.apply(elements.toggle.checked ? 'letter' : 'emoji'))
    this.apply(localStorage.getItem(StorageKey) === 'letter' ? 'letter' : 'emoji')
  }

  private apply(display: AnimalDisplay): void {
    this.elements.toggle.checked = display === 'letter'
    this.elements.mode.textContent = display === 'letter' ? 'Showing letters' : 'Showing emojis'
    localStorage.setItem(StorageKey, display)
    this.onChange(display)
  }
}
