import type { GameSnapshot } from './models/world.ts'

export class UnsavedProgress {
  private savedState: string | null = null

  markSaved(game: GameSnapshot | null): void {
    this.savedState = game ? stateKey(game) : null
  }

  existsIn(game: GameSnapshot | null): boolean {
    if (!game)
      return false

    const isEmpty = game.iteration === 0 && game.animals.length === 0

    return !isEmpty && stateKey(game) !== this.savedState
  }
}

function stateKey(game: GameSnapshot): string {
  return JSON.stringify([game.gameId, game.iteration, game.animals])
}
