import type { GameSnapshot, SpeciesDescriptor } from '../models/world.ts'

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
