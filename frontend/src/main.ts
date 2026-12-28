import 'bootstrap/dist/css/bootstrap.css'
import './style.css'
import { renderBoard, renderCounts, renderSpeciesButtons } from './components/board.ts'
import type { GameSnapshot, SpeciesDescriptor } from './models/world.ts'

function element<T extends HTMLElement>(selector: string): T {
  const found = document.querySelector<T>(selector)
  if (!found) throw new Error(`Element ${selector} is missing from index.html`)
  return found
}

const board = element('#board')
const counts = element('#animal-counts')
const iteration = element('#iteration')
const speciesButtons = element('#species-buttons')

// Sample data until Savanna.API is available. Deleted in step 6
const sampleSpecies: SpeciesDescriptor[] = [
  { id: 'Antelope', displayName: 'Antelope', symbol: '🦌', key: 'A' },
  { id: 'Lion', displayName: 'Lion', symbol: '🦁', key: 'L' },
  { id: 'Cheetah', displayName: 'Cheetah', symbol: '🐆', key: 'C' },
]

const sampleGame: GameSnapshot = {
  gameId: 'sample-game',
  width: 20,
  height: 12,
  iteration: 42,
  isRunning: false,
  animals: [
    { id: 'antelope-1', species: 'Antelope', x: 0, y: 0, health: 20 },
    { id: 'antelope-2', species: 'Antelope', x: 7, y: 3, health: 14.5 },
    { id: 'antelope-3', species: 'Antelope', x: 12, y: 8, health: 9 },
    { id: 'lion-1', species: 'Lion', x: 4, y: 5, health: 17.5 },
    { id: 'lion-2', species: 'Lion', x: 19, y: 11, health: 6 },
    { id: 'cheetah-1', species: 'Cheetah', x: 15, y: 2, health: 11.5 },
  ],
}

function render(game: GameSnapshot): void {
  renderBoard(board, game, sampleSpecies)
  renderCounts(counts, game, sampleSpecies)
  iteration.textContent = String(game.iteration)
}

renderSpeciesButtons(speciesButtons, sampleSpecies, (speciesId) => console.log(`Add ${speciesId}`))
render(sampleGame)
