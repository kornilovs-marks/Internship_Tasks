import type { SpeciesDescriptor } from '../models/world.ts'

// Renders buttons for each species and attaches the provided callback to the click event 
export function renderSpeciesButtons(container: HTMLElement, species: SpeciesDescriptor[], 
  onAdd: (speciesId: string) => void): void {
  container.replaceChildren(
    ...species.map((descriptor) => {
      const button = document.createElement('button')

      button.type = 'button'
      button.className = 'btn btn-outline theme-secondary'
      button.title = `Shortcut: ${descriptor.key.toUpperCase()}`
      button.textContent = `${descriptor.symbol} ${descriptor.displayName}`
      button.addEventListener('click', () => onAdd(descriptor.id))

      return button
    }),
  )
}
