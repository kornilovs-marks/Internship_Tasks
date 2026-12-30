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

function cellClasses(animal: AnimalSnapshot | undefined, selectedAnimalId: string | null): string {
  if (!animal)
    return `${CellClass} ${EmptyCellClass}`

  const background = speciesBackground[animal.species] ?? UnknownSpeciesClass
  const selected = animal.id === selectedAnimalId ? 'board-selected' : ''

  return `${CellClass} ${background} board-animal ${selected}`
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

    cell.className = cellClasses(animal, selectedAnimalId)
    cell.textContent = animal ? (symbols.get(animal.species) ?? UnknownSymbol) : ''
    cell.title = animal ? `${animal.species} (HP ${animal.health.toFixed(1)}): click for details` : ''
  })
}

export function animalAtCell(container: HTMLElement, cell: Element, game: GameSnapshot): AnimalSnapshot | undefined {
  const index = Array.prototype.indexOf.call(container.children, cell)

  if (index < 0)
    return undefined

  const x = index % game.width
  const y = Math.floor(index / game.width)

  return game.animals.find((animal) => animal.x === x && animal.y === y)
}
