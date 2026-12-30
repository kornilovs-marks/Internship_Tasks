import type { SpeciesDescriptor } from '../models/world.ts'

// GET /api/species: the species the server loaded from its plugins
export async function fetchSpecies(): Promise<SpeciesDescriptor[]> {
  const response = await fetch('/api/species')

  if (!response.ok)
    throw new Error(`Loading species failed with HTTP ${response.status}`)

  return (await response.json()) as SpeciesDescriptor[]
}
