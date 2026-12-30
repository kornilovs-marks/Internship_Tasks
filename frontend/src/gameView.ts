import { renderCounts } from './components/animalCounts.ts'
import { renderAnimalDetails } from './components/animalDetails.ts'
import { animalAtCell, renderBoard, type AnimalDisplay } from './components/board.ts'
import { renderSpeciesButtons } from './components/speciesButtons.ts'
import type { GameSnapshot, SpeciesDescriptor } from './models/world.ts'

interface GameViewElements {
  board: HTMLElement
  animalDetails: HTMLElement
  counts: HTMLElement
  iteration: HTMLElement
  speciesButtons: HTMLElement
  startButton: HTMLButtonElement
  pauseButton: HTMLButtonElement
}

export class GameView {
  private readonly elements: GameViewElements
  private species: SpeciesDescriptor[] = []
  private display: AnimalDisplay = 'emoji'
  private shownGame: GameSnapshot | null = null
  private selectedAnimalId: string | null = null
  private connected = false

  constructor(elements: GameViewElements) {
    this.elements = elements
    elements.board.addEventListener('click', (event) => this.selectAnimal(event))
  }

  get game(): GameSnapshot | null {
    return this.shownGame
  }

  get isConnected(): boolean {
    return this.connected
  }

  render(game: GameSnapshot): void {
    const isDifferentGame = game.gameId !== this.shownGame?.gameId

    if (isDifferentGame)
      this.selectedAnimalId = null

    this.shownGame = game
    this.drawBoard()
    renderCounts(this.elements.counts, game, this.species)
    this.elements.iteration.textContent = String(game.iteration)
    this.updateGameButtons()
  }

  showSpecies(species: SpeciesDescriptor[], onAdd: (speciesId: string) => void): void {
    this.species = species
    renderSpeciesButtons(this.elements.speciesButtons, species, onAdd)
    this.updateSpeciesButtons()
  }

  setDisplay(display: AnimalDisplay): void {
    this.display = display
    this.drawBoard()
  }

  // Updates the state of the game view based on the connection status and selected animal selection status
  setConnected(connected: boolean): void {
    this.connected = connected
    this.updateSpeciesButtons()
    this.updateGameButtons()
  }

  private drawBoard(): void {
    if (!this.shownGame)
      return

    const { board, animalDetails } = this.elements
    renderBoard(board, this.shownGame, this.species, this.display, this.selectedAnimalId)
    renderAnimalDetails(animalDetails, this.selectedAnimalId, this.shownGame, this.species)
  }

  private selectAnimal(event: MouseEvent): void {
    if (!this.shownGame || !(event.target instanceof Element))
      return

    const cell = event.target.closest('#board > *')

    if (!cell)
      return

    const animal = animalAtCell(this.elements.board, cell, this.shownGame)
    const isNewSelection = animal !== undefined && animal.id !== this.selectedAnimalId
    this.selectedAnimalId = isNewSelection ? animal.id : null
    this.drawBoard()
  }

  private updateGameButtons(): void {
    const playableGame = this.connected ? this.shownGame : null
    this.elements.startButton.disabled = playableGame === null || playableGame.isRunning
    this.elements.pauseButton.disabled = playableGame === null || !playableGame.isRunning
  }

  private updateSpeciesButtons(): void {
    this.elements.speciesButtons
      .querySelectorAll('button')
      .forEach((button) => (button.disabled = !this.connected))
  }
}
