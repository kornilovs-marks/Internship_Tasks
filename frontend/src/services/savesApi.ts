export interface GameSaveSummary {
  id: string
  name: string
  iteration: number
  updatedAt: string
  animalCounts: Record<string, number>
}

// GET /api/saves: the signed-in user's saves, newest first
export async function listSaves(): Promise<GameSaveSummary[]> {
  const response = await fetch('/api/saves')
  if (!response.ok) throw new Error(await readError(response, 'Loading your saves failed.'))
  return (await response.json()) as GameSaveSummary[]
}

// POST /api/saves: saves the running game; saving the same game again updates its save
export async function saveGame(gameId: string): Promise<GameSaveSummary> {
  const response = await fetch('/api/saves', {
    method: 'POST',
    headers: { 'Content-Type': 'application/json' },
    body: JSON.stringify({ gameId }),
  })
  if (!response.ok) throw new Error(await readError(response, 'Saving the game failed.'))
  return (await response.json()) as GameSaveSummary
}

// POST /api/saves/{id}/load: the server starts the save as a running game and returns its ID to join over SignalR
export async function loadSave(saveId: string): Promise<string> {
  const response = await fetch(`/api/saves/${saveId}/load`, { method: 'POST' })
  if (!response.ok) throw new Error(await readError(response, 'Loading the game failed.'))
  return ((await response.json()) as { gameId: string }).gameId
}

async function readError(response: Response, fallback: string): Promise<string> {
  if (response.status === 401) return 'You are signed out. Log in again to use saves.'
  try {
    const problem = (await response.json()) as { detail?: string; title?: string }
    return problem.detail ?? problem.title ?? fallback
  } catch {
    return fallback
  }
}
