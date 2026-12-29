import 'bootstrap/dist/css/bootstrap.css'
import './style.css'
import { renderBoard, renderCounts, renderSpeciesButtons } from './components/board.ts'
import type { GameSnapshot, SpeciesDescriptor } from './models/world.ts'
import { GameConnection } from './services/gameConnection.ts'
import { fetchSpecies } from './services/speciesApi.ts'
import { SavePanel } from './components/savePanel.ts'
import { UserMenu } from './components/userMenu.ts'
import { AuthDialog } from './components/authDialog.ts'
import { ConfirmDialog } from './components/confirmDialog.ts'
import { logout } from './services/authApi.ts'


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

let species: SpeciesDescriptor[] = []
let connected = false
let currentGameId: string | null = null
let shownGame: GameSnapshot | null = null
let savedState: string | null = null


function showSignedIn(email: string): void {
  userMenu.showSignedIn(email)
  void savePanel.showSignedIn()
}

async function signOut(): Promise<void> {
  if (hasUnsavedProgress() && !(await leaveDialog.ask())) return

  try {
    await logout()
    userMenu.showSignedOut()
    savePanel.showSignedOut()

    // Logging out clears the board: the server ends the current game and starts an empty one at iteration 0
    if (connected) await send(() => game.createGame())
  } catch (error) {
    showMessage(error instanceof Error ? error.message : String(error))
  }
}

// Save Game and load Previous Game, shown only to signed-in users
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


// Sign-in: the top-right button opens the login dialog; once signed in it shows the email with a Log out menu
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

function render(game: GameSnapshot): void {
  shownGame = game
  currentGameId = game.gameId
  renderBoard(board, game, species, 'emoji')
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

startButton.addEventListener('click', () => void send(() => game.start()))
pauseButton.addEventListener('click', () => void send(() => game.pause()))

// Same keys as the console app: each species' key adds one of it (not while typing in an input)
document.addEventListener('keydown', (event) => {
  if (event.ctrlKey || event.metaKey || event.altKey) return
  if (event.target instanceof HTMLInputElement) return
  const match = species.find((descriptor) => descriptor.key.toLowerCase() === event.key.toLowerCase())
  if (match) addAnimal(match.id)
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

window.addEventListener('beforeunload', (event) => {
  if (hasUnsavedProgress()) event.preventDefault()
})

void startUp()
