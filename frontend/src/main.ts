import 'bootstrap/dist/css/bootstrap.css'
import './style.css'
import { AuthDialog } from './components/authDialog.ts'
import {
  animalAtCell,
  renderAnimalDetails,
  renderBoard,
  renderCounts,
  renderSpeciesButtons,
  type AnimalDisplay,
} from './components/board.ts'
import { ConfirmDialog } from './components/confirmDialog.ts'
import { SavePanel } from './components/savePanel.ts'
import { UserMenu } from './components/userMenu.ts'
import type { GameSnapshot, SpeciesDescriptor } from './models/world.ts'
import { getCurrentUser, logout } from './services/authApi.ts'
import { GameConnection } from './services/gameConnection.ts'
import { fetchSpecies } from './services/speciesApi.ts'

function element<T extends HTMLElement>(selector: string): T {
  const found = document.querySelector<T>(selector)
  if (!found) throw new Error(`Element ${selector} is missing from index.html`)
  return found
}

const board = element('#board')
const counts = element('#animal-counts')
const iteration = element('#iteration')
const speciesButtons = element('#species-buttons')
const startButton = element<HTMLButtonElement>('#start-button')
const pauseButton = element<HTMLButtonElement>('#pause-button')
const message = element('#game-message')
const animalDetails = element('#animal-details')

let species: SpeciesDescriptor[] = []
let connected = false
let currentGameId: string | null = null
let shownGame: GameSnapshot | null = null
let savedState: string | null = null
let animalDisplay: AnimalDisplay = 'emoji'
let selectedAnimalId: string | null = null

function showMessage(text: string | null): void {
  message.textContent = text ?? ''
  message.classList.toggle('d-none', text === null)
}

function stateKey(game: GameSnapshot): string {
  return JSON.stringify([game.gameId, game.iteration, game.animals])
}

function markSaved(): void {
  savedState = shownGame ? stateKey(shownGame) : null
}

function hasUnsavedProgress(): boolean {
  if (!shownGame) return false
  const empty = shownGame.iteration === 0 && shownGame.animals.length === 0
  return !empty && stateKey(shownGame) !== savedState
}

function drawBoard(game: GameSnapshot): void {
  renderBoard(board, game, species, animalDisplay, selectedAnimalId)
  renderAnimalDetails(animalDetails, selectedAnimalId, game, species)
}

function render(game: GameSnapshot): void {
  if (game.gameId !== currentGameId) selectedAnimalId = null
  shownGame = game
  currentGameId = game.gameId
  drawBoard(game)
  renderCounts(counts, game, species)
  iteration.textContent = String(game.iteration)
  startButton.disabled = !connected || game.isRunning
  pauseButton.disabled = !connected || !game.isRunning
}

function setControlsEnabled(enabled: boolean): void {
  connected = enabled
  speciesButtons.querySelectorAll('button').forEach((button) => (button.disabled = !enabled))
  if (!enabled) {
    startButton.disabled = true
    pauseButton.disabled = true
  }
}

const game = new GameConnection((pushed) => {
  if (pushed.gameId === currentGameId) render(pushed)
}, () => {
  setControlsEnabled(false)
  showMessage('Lost the connection to the server. Reload the page to start a new game.')
})

// Runs a hub call and draws the state it returns; errors are shown under the buttons
async function send(action: () => Promise<GameSnapshot>): Promise<void> {
  try {
    render(await action())
    showMessage(null)
  } catch (error) {
    showMessage(error instanceof Error ? error.message : String(error))
  }
}

function addAnimal(speciesId: string): void {
  if (connected) void send(() => game.addAnimal(speciesId))
}

board.addEventListener('click', (event) => {
  if (!shownGame || !(event.target instanceof Element)) return
  const cell = event.target.closest('#board > *')
  if (!cell) return
  const animal = animalAtCell(board, cell, shownGame)
  selectedAnimalId = animal && animal.id !== selectedAnimalId ? animal.id : null
  drawBoard(shownGame)
})

startButton.addEventListener('click', () => void send(() => game.start()))
pauseButton.addEventListener('click', () => void send(() => game.pause()))

const savePanel = new SavePanel(
  {
    section: element('#save-section'),
    saveButton: element('#save-button'),
    loadButton: element('#load-button'),
    status: element('#save-status'),
  },
  {
    currentGameId: () => currentGameId,
    joinGame: (gameId) => game.joinGame(gameId),
    showGame: (loaded) => {
      render(loaded)
      showMessage(null)
    },
    onSaved: markSaved,
  },
)

function showSignedIn(email: string): void {
  userMenu.showSignedIn(email)
  void savePanel.showSignedIn()
}

const userMenu = new UserMenu(
  {
    signInButton: element('#sign-in-button'),
    userMenu: element('#user-menu'),
    userMenuButton: element('#user-menu-button'),
    logoutButton: element('#logout-button'),
  },
  () => authDialog.open(),
  () => void signOut(),
)

const authDialog = new AuthDialog(
  {
    dialog: element('#auth-dialog'),
    title: element('#auth-dialog-title'),
    loginForm: element('#login-form'),
    registerForm: element('#register-form'),
    loginMessage: element('#login-message'),
    registerMessage: element('#register-message'),
    showRegister: element('#show-register'),
    showLogin: element('#show-login'),
  },
  showSignedIn,
)

const leaveDialog = new ConfirmDialog({
  dialog: element('#leave-dialog'),
  proceedButton: element('#leave-proceed'),
})

async function signOut(): Promise<void> {
  if (hasUnsavedProgress() && !(await leaveDialog.ask())) return

  try {
    await logout()
    userMenu.showSignedOut()
    savePanel.showSignedOut()

    if (connected) await send(() => game.createGame())
  } catch (error) {
    showMessage(error instanceof Error ? error.message : String(error))
  }
}

async function restoreSignIn(): Promise<void> {
  try {
    const user = await getCurrentUser()
    if (user) showSignedIn(user.email)
  } catch {
    // Server not reachable: stay signed out
  }
}

document.addEventListener('keydown', (event) => {
  if (event.ctrlKey || event.metaKey || event.altKey) return
  if (event.target instanceof HTMLInputElement) return
  const match = species.find((descriptor) => descriptor.key.toLowerCase() === event.key.toLowerCase())
  if (match) addAnimal(match.id)
})

const displayToggle = element<HTMLInputElement>('#display-toggle')
const displayMode = element('#display-mode')
const DisplayStorageKey = 'savanna.animalDisplay'

function setAnimalDisplay(display: AnimalDisplay): void {
  animalDisplay = display
  displayToggle.checked = display === 'letter'
  displayMode.textContent = display === 'letter' ? 'Showing letters' : 'Showing emojis'
  localStorage.setItem(DisplayStorageKey, display)
  if (shownGame) drawBoard(shownGame)
}

displayToggle.addEventListener('change', () => setAnimalDisplay(displayToggle.checked ? 'letter' : 'emoji'))
setAnimalDisplay(localStorage.getItem(DisplayStorageKey) === 'letter' ? 'letter' : 'emoji')

window.addEventListener('beforeunload', (event) => {
  if (hasUnsavedProgress()) event.preventDefault()
})

async function startUp(): Promise<void> {
  try {
    species = await fetchSpecies()
    renderSpeciesButtons(speciesButtons, species, addAnimal)
    setControlsEnabled(false)

    await game.connect()
    setControlsEnabled(true)
    render(await game.createGame())
  } catch (error) {
    setControlsEnabled(false)
    const reason = error instanceof Error ? error.message : String(error)
    showMessage(`Cannot reach Savanna.API (${reason}). Is it running?`)
  }
}

void restoreSignIn()
void startUp()
