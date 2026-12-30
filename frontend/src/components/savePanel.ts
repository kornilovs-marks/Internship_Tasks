import type { GameSnapshot } from '../models/world.ts'
import { listSaves, loadSave, saveGame, SignedOutError, type GameSaveSummary } from '../services/savesApi.ts'
import { errorText } from '../utils/errorText.ts'
import { showStatus } from '../utils/statusMessage.ts'

interface SavePanelElements {
  section: HTMLElement
  saveButton: HTMLButtonElement
  loadButton: HTMLButtonElement
  status: HTMLElement
}

interface SavePanelActions {
  currentGameId: () => string | null
  confirmLeave: () => Promise<boolean>
  joinGame: (gameId: string) => Promise<GameSnapshot>
  showGame: (game: GameSnapshot) => void
  onSaved: () => void
  onLoginExpired: () => void
}

export class SavePanel {
  private readonly elements: SavePanelElements
  private readonly actions: SavePanelActions
  private latest: GameSaveSummary | null = null
  private connected = false
  private busy = false

  constructor(elements: SavePanelElements, actions: SavePanelActions) {
    this.elements = elements
    this.actions = actions
    elements.saveButton.addEventListener('click', () => void this.save())
    elements.loadButton.addEventListener('click', () => void this.load())
    this.updateButtons()
  }

  setConnected(connected: boolean): void {
    this.connected = connected
    this.updateButtons()
  }

  async showSignedIn(): Promise<void> {
    this.elements.section.classList.remove('d-none')
    showStatus(this.elements.status, null)
    try {
      this.setLatest((await listSaves())[0] ?? null)
    } catch (error) {
      this.setLatest(null)
      this.showError(error)
    }
  }

  showSignedOut(): void {
    this.elements.section.classList.add('d-none')
    this.setLatest(null)
    showStatus(this.elements.status, null)
  }

  private async save(): Promise<void> {
    const gameId = this.actions.currentGameId()

    if (!gameId)
      return

    await this.whileBusy(async () => {
      const saved = await saveGame(gameId)
      this.setLatest(saved)
      this.actions.onSaved()
      showStatus(this.elements.status, `Saved at iteration ${saved.iteration}.`, 'success')
    })
  }

  private async load(): Promise<void> {
    const save = this.latest

    if (!save)
      return

    const canLeave = await this.actions.confirmLeave()

    if (!canLeave)
      return

    await this.whileBusy(async () => {
      const gameId = await loadSave(save.id)
      const game = await this.actions.joinGame(gameId)
      this.actions.showGame(game)
      this.actions.onSaved()
      showStatus(this.elements.status, `Loaded the game from iteration ${game.iteration}.`, 'success')
    })
  }

  private setLatest(save: GameSaveSummary | null): void {
    this.latest = save
    this.elements.loadButton.classList.toggle('d-none', save === null)
  }

  private showError(error: unknown): void {
    if (error instanceof SignedOutError) {
      this.actions.onLoginExpired()

      return
    }

    showStatus(this.elements.status, errorText(error))
  }

  private updateButtons(): void {
    const disabled = this.busy || !this.connected
    this.elements.saveButton.disabled = disabled
    this.elements.loadButton.disabled = disabled
  }

  // Disables both buttons while a request runs, so a save and a load cannot overlap
  private async whileBusy(action: () => Promise<void>): Promise<void> {
    this.busy = true
    this.updateButtons()
    try {
      await action()
    } catch (error) {
      this.showError(error)
    } finally {
      this.busy = false
      this.updateButtons()
    }
  }
}
