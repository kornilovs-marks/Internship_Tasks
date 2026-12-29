import type { GameSnapshot } from '../models/world.ts'
import { listSaves, loadSave, saveGame, type GameSaveSummary } from '../services/savesApi.ts'

interface SavePanelElements {
  section: HTMLElement
  saveButton: HTMLButtonElement
  loadButton: HTMLButtonElement
  status: HTMLElement
}

interface SavePanelActions {
  currentGameId: () => string | null
  joinGame: (gameId: string) => Promise<GameSnapshot>
  showGame: (game: GameSnapshot) => void
  onSaved: () => void
}

export class SavePanel {
  private readonly elements: SavePanelElements
  private readonly actions: SavePanelActions
  private latest: GameSaveSummary | null = null

  constructor(elements: SavePanelElements, actions: SavePanelActions) {
    this.elements = elements
    this.actions = actions
    elements.saveButton.addEventListener('click', () => void this.save())
    elements.loadButton.addEventListener('click', () => void this.load())
  }

  async showSignedIn(): Promise<void> {
    this.elements.section.classList.remove('d-none')
    this.setStatus(null)
    try {
      this.setLatest((await listSaves())[0] ?? null)
    } catch (error) {
      this.setLatest(null)
      this.setStatus(errorText(error), 'danger')
    }
  }

  showSignedOut(): void {
    this.elements.section.classList.add('d-none')
    this.setLatest(null)
    this.setStatus(null)
  }

  private async save(): Promise<void> {
    const gameId = this.actions.currentGameId()
    if (!gameId) return

    await this.whileBusy(async () => {
      const saved = await saveGame(gameId)
      this.setLatest(saved)
      this.actions.onSaved()
      this.setStatus(`Saved at iteration ${saved.iteration}.`, 'success')
    })
  }

  private async load(): Promise<void> {
    const save = this.latest
    if (!save) return

    await this.whileBusy(async () => {
      const gameId = await loadSave(save.id)
      const game = await this.actions.joinGame(gameId)
      this.actions.showGame(game)
      this.actions.onSaved()
      this.setStatus(`Loaded the game from iteration ${game.iteration}.`, 'success')
    })
  }

  private setLatest(save: GameSaveSummary | null): void {
    this.latest = save
    this.elements.loadButton.classList.toggle('d-none', save === null)
  }

  private setStatus(text: string | null, tone: 'success' | 'danger' = 'success'): void {
    const { status } = this.elements
    status.textContent = text ?? ''
    status.classList.toggle('d-none', text === null)
    status.classList.toggle('fg-success', tone === 'success')
    status.classList.toggle('fg-danger', tone === 'danger')
  }

  // Disables both buttons while a request runs, so a save and a load cannot overlap
  private async whileBusy(action: () => Promise<void>): Promise<void> {
    const { saveButton, loadButton } = this.elements
    saveButton.disabled = loadButton.disabled = true
    try {
      await action()
    } catch (error) {
      this.setStatus(errorText(error), 'danger')
    } finally {
      saveButton.disabled = loadButton.disabled = false
    }
  }
}

function errorText(error: unknown): string {
  return error instanceof Error ? error.message : String(error)
}
