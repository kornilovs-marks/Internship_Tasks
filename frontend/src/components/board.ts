import type { GameSnapshot, SpeciesDescriptor } from '../models/world.ts'

const UnknownSymbol = '??'
const CellClass = 'ratio-1x1 d-grid place-items-center rounded-1 fw-medium text-sm'
const EmptyCellClass = 'bg-2'
const UnknownSpeciesClass = 'bg-subtle-secondary'

// Bootstrap background per species
const speciesBackground: Record<string, string> = {
  Antelope: 'bg-subtle-success',
  Lion: 'bg-subtle-danger',
  Cheetah: 'bg-subtle-warning',
}

export type AnimalDisplay = 'emoji' | 'letter'

function animalLabel(descriptor: SpeciesDescriptor, display: AnimalDisplay): string {
  return display === 'emoji' ? descriptor.symbol : descriptor.key.toUpperCase()
}

// Draws the field as a CSS grid, one cell per position. The cells are created once per field size and only updated afterwards
export function renderBoard(container: HTMLElement, game: GameSnapshot, species: SpeciesDescriptor[], display: AnimalDisplay): void {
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
  })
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

// Adds animal of each species by pressing buttons
export function renderSpeciesButtons(container: HTMLElement, species: SpeciesDescriptor[], onAdd: (speciesId: string) => void): void {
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