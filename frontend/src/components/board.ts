import type { AnimalSnapshot, GameSnapshot, SpeciesDescriptor } from '../models/world.ts'

const UnknownSymbol = '??'
const CellClass = 'ratio-1x1 d-grid place-items-center rounded-1 fw-medium text-sm'
const EmptyCellClass = 'bg-2'
const UnknownSpeciesClass = 'bg-subtle-secondary'

// Bootstrap background per species; species added by plugins fall back to UnknownSpeciesClass
const speciesBackground: Record<string, string> = {
  Antelope: 'bg-subtle-success',
  Lion: 'bg-subtle-danger',
  Cheetah: 'bg-subtle-warning',
}

export type AnimalDisplay = 'emoji' | 'letter'

function animalLabel(descriptor: SpeciesDescriptor, display: AnimalDisplay): string {
  return display === 'emoji' ? descriptor.symbol : descriptor.key.toUpperCase()
}

// Draws the field as a CSS grid, one cell per position, like ConsoleRenderer does in the console app.
// The cells are created once per field size and only updated afterwards, because the server sends a new state every tick
export function renderBoard(
  container: HTMLElement,
  game: GameSnapshot,
  species: SpeciesDescriptor[],
  display: AnimalDisplay,
  selectedAnimalId: string | null = null,
): void {
  const cellCount = game.width * game.height

  if (container.childElementCount !== cellCount) {
    container.style.gridTemplateColumns = `repeat(${game.width}, 1fr)`
    container.replaceChildren(...Array.from({ length: cellCount }, () => document.createElement('div')))
  }

  const symbols = new Map(species.map((descriptor) => [descriptor.id, animalLabel(descriptor, display)]))
  const animalsByCell = new Map(game.animals.map((animal) => [animal.y * game.width + animal.x, animal]))

  Array.from(container.children).forEach((element, index) => {
    const cell = element as HTMLElement
    const animal = animalsByCell.get(index)

    cell.className = `${CellClass} ${animal ? (speciesBackground[animal.species] ?? UnknownSpeciesClass) : EmptyCellClass}`
    cell.textContent = animal ? (symbols.get(animal.species) ?? UnknownSymbol) : ''
    cell.title = animal ? `${animal.species} (HP ${animal.health.toFixed(1)}): click for details` : ''
    cell.classList.toggle('board-animal', animal !== undefined)
    cell.classList.toggle('board-selected', animal !== undefined && animal.id === selectedAnimalId)
  })
}

export function animalAtCell(container: HTMLElement, cell: Element, game: GameSnapshot): AnimalSnapshot | undefined {
  const index = Array.prototype.indexOf.call(container.children, cell)
  if (index < 0) return undefined
  const x = index % game.width
  const y = Math.floor(index / game.width)
  return game.animals.find((animal) => animal.x === x && animal.y === y)
}

export function renderAnimalDetails(
  panel: HTMLElement,
  selectedAnimalId: string | null,
  game: GameSnapshot,
  species: SpeciesDescriptor[],
): void {
  const hint = panel.querySelector<HTMLElement>('[data-details="hint"]')!
  const stats = panel.querySelector<HTMLElement>('[data-details="stats"]')!
  const animal = selectedAnimalId ? game.animals.find((candidate) => candidate.id === selectedAnimalId) : undefined

  hint.classList.toggle('d-none', animal !== undefined)
  stats.classList.toggle('d-none', animal === undefined)
  hint.textContent = selectedAnimalId && !animal
    ? 'That animal is no longer on the board. Click another animal to see its details.'
    : 'Click an animal on the board to see its details.'
  if (!animal) return

  const descriptor = species.find((candidate) => candidate.id === animal.species)
  const set = (name: string, value: string): void => {
    stats.querySelector<HTMLElement>(`[data-details="${name}"]`)!.textContent = value
  }

  set('species', descriptor ? `${descriptor.symbol} ${descriptor.displayName}` : animal.species)
  set('age', `${animal.age} ${animal.age === 1 ? 'iteration' : 'iterations'}`)
  set('health', `${animal.health.toFixed(1)} / ${animal.maxHealth.toFixed(0)}`)
  set('offspring', String(animal.offspringCount))
}

// Lists how many living animals of each species are on the board
export function renderCounts(list: HTMLElement, game: GameSnapshot, species: SpeciesDescriptor[]): void {
  list.replaceChildren(
    ...species.map((descriptor) => {
      const count = game.animals.filter((animal) => animal.species === descriptor.id).length

      const item = document.createElement('div')
      item.className = 'd-flex justify-content-between fg-3'
      item.textContent = descriptor.displayName

      const value = document.createElement('span')
      value.className = 'fg-body fw-semibold font-tabular-nums'
      value.textContent = String(count)

      item.append(value)
      return item
    }),
  )
}

// One button per species; clicking it, or pressing its key, adds that animal
export function renderSpeciesButtons(
  container: HTMLElement,
  species: SpeciesDescriptor[],
  onAdd: (speciesId: string) => void,
): void {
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
