import { readProblem } from './readProblem.ts'

export class SignedOutError extends Error {}

export interface GameSaveSummary {
  id: string
  name: string
  iteration: number
  updatedAt: string
  animalCounts: Record<string, number>
}

// GET /api/saves: the signed-in user's saves
export async function listSaves(): Promise<GameSaveSummary[]> {
  const response = await fetch('/api/saves')
  await ensureOk(response, 'Loading your saves failed.')
  
  return (await response.json()) as GameSaveSummary[]
}

// POST /api/saves: saves the running game
export async function saveGame(gameId: string): Promise<GameSaveSummary> {
  const response = await fetch('/api/saves', {
    method: 'POST',
    headers: { 'Content-Type': 'application/json' },
    body: JSON.stringify({ gameId }),
  })
  await ensureOk(response, 'Saving the game failed.')
  
  return (await response.json()) as GameSaveSummary
}

// POST /api/saves/{id}/load: the server starts the save as a running game and returns its ID to join over SignalR
export async function loadSave(saveId: string): Promise<string> {
  const response = await fetch(`/api/saves/${saveId}/load`, { method: 'POST' })
  await ensureOk(response, 'Loading the game failed.')
  
  return ((await response.json()) as { gameId: string }).gameId
}

async function ensureOk(response: Response, fallback: string): Promise<void> {
  if (response.status === 401) 
    throw new SignedOutError('You are signed out. Log in again to use saves.')
  
  if (!response.ok) 
    throw new Error(await readProblem(response, fallback))
}
