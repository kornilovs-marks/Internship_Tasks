import { HubConnectionBuilder, LogLevel, type HubConnection } from '@microsoft/signalr'
import type { GameSnapshot } from '../models/world.ts'

// Talks to Savanna.API's GameHub. Every method returns the game state after the change;
// while the game runs, the server also pushes a new state every tick through onSnapshot
export class GameConnection {
  private readonly connection: HubConnection

  constructor(onSnapshot: (snapshot: GameSnapshot) => void, onClose: (error?: Error) => void) {
    this.connection = new HubConnectionBuilder()
      .withUrl('/hubs/game')
      .configureLogging(LogLevel.Warning)
      .build()

    // Name must match GameBroadcaster.SnapshotMessage on the server
    this.connection.on('snapshot', onSnapshot)
    this.connection.onclose(onClose)
  }

  async connect(): Promise<void> {
    await this.connection.start()
  }

  createGame(): Promise<GameSnapshot> {
    return this.connection.invoke<GameSnapshot>('CreateGame')
  }

  start(): Promise<GameSnapshot> {
    return this.connection.invoke<GameSnapshot>('Start')
  }

  joinGame(gameId: string): Promise<GameSnapshot> {
    return this.connection.invoke<GameSnapshot>('JoinGame', gameId)
  }

  pause(): Promise<GameSnapshot> {
    return this.connection.invoke<GameSnapshot>('Pause')
  }

  addAnimal(speciesId: string): Promise<GameSnapshot> {
    return this.connection.invoke<GameSnapshot>('AddAnimal', speciesId)
  }
}
