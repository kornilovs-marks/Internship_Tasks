import type { GameSnapshot, SpeciesDescriptor } from '../models/world.ts'

export function renderAnimalDetails(panel: HTMLElement, selectedAnimalId: string | null, game: GameSnapshot, species: SpeciesDescriptor[]): void {
  const hint = panel.querySelector<HTMLElement>('[data-details="hint"]')!
  const stats = panel.querySelector<HTMLElement>('[data-details="stats"]')!
  const animal = selectedAnimalId ? game.animals.find((candidate) => candidate.id === selectedAnimalId) : undefined

  hint.classList.toggle('d-none', animal !== undefined)
  stats.classList.toggle('d-none', animal === undefined)

  const hintText = selectedAnimalId && !animal
    ? 'That animal is no longer on the board. Click another animal to see its details.'
    : 'Click an animal on the board to see its details.'

  if (hint.textContent !== hintText)
    hint.textContent = hintText

  if (!animal)
    return

  const descriptor = species.find((candidate) => candidate.id === animal.species)
  const set = (name: string, value: string): void => {
    stats.querySelector<HTMLElement>(`[data-details="${name}"]`)!.textContent = value
  }

  set('species', descriptor ? `${descriptor.symbol} ${descriptor.displayName}` : animal.species)
  set('age', `${animal.age} ${animal.age === 1 ? 'iteration' : 'iterations'}`)
  set('health', `${animal.health.toFixed(1)} / ${animal.maxHealth.toFixed(0)}`)
  set('offspring', String(animal.offspringCount))
}
