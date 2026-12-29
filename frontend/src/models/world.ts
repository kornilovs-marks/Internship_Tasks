// Savanna.API.Controllers.SpeciesResponse
export interface SpeciesDescriptor {
  id: string
  displayName: string
  symbol: string
  key: string
}

// Savanna.API.GameRunner.AnimalSnapshot
export interface AnimalSnapshot {
  id: string
  species: string
  x: number
  y: number
  health: number
  maxHealth: number
  age: number
  offspringCount: number
}

// Savanna.API.GameRunner.GameSnapshot
export interface GameSnapshot {
  gameId: string
  width: number
  height: number
  iteration: number
  isRunning: boolean
  animals: AnimalSnapshot[]
}