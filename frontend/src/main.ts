import 'bootstrap/dist/css/bootstrap.css'
import './style.css'
import { AuthDialog } from './components/authDialog.ts'
import { ConfirmDialog } from './components/confirmDialog.ts'
import { DisplayToggle } from './components/displayToggle.ts'
import { SavePanel } from './components/savePanel.ts'
import { UserMenu } from './components/userMenu.ts'
import { GameView } from './gameView.ts'
import type { GameSnapshot, SpeciesDescriptor } from './models/world.ts'
import { getCurrentUser, logout } from './services/authApi.ts'
import { GameConnection } from './services/gameConnection.ts'
import { fetchSpecies } from './services/speciesApi.ts'
import { UnsavedProgress } from './unsavedProgress.ts'
import { errorText } from './utils/errorText.ts'
import { showStatus } from './utils/statusMessage.ts'

function element<T extends HTMLElement>(selector: string): T {
  const found = document.querySelector<T>(selector)

  if (!found)
    throw new Error(`Element ${selector} is missing from index.html`)

  return found
}

const startButton = element<HTMLButtonElement>('#start-button')
const pauseButton = element<HTMLButtonElement>('#pause-button')
const message = element('#game-message')

let species: SpeciesDescriptor[] = []

const unsavedProgress = new UnsavedProgress()

const gameView = new GameView({
  board: element('#board'),
  animalDetails: element('#animal-details'),
  counts: element('#animal-counts'),
  iteration: element('#iteration'),
  speciesButtons: element('#species-buttons'),
  startButton,
  pauseButton,
})

new DisplayToggle(
  {
    toggle: element('#display-toggle'),
    mode: element('#display-mode'),
  },
  (display) => gameView.setDisplay(display),
)

const leaveDialog = new ConfirmDialog({
  dialog: element('#leave-dialog'),
  proceedButton: element('#leave-proceed'),
})

const game = new GameConnection(showPushedGame, handleConnectionLost)

const savePanel = new SavePanel(
  {
    section: element('#save-section'),
    saveButton: element('#save-button'),
    loadButton: element('#load-button'),
    status: element('#save-status'),
  },
  {
    currentGameId: () => gameView.game?.gameId ?? null,
    confirmLeave,
    joinGame: (gameId) => game.joinGame(gameId),
    showGame: (loaded) => {
      gameView.render(loaded)
      showMessage(null)
    },
    onSaved: () => unsavedProgress.markSaved(gameView.game),
    onLoginExpired: handleExpiredLogin,
  },
)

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

function showMessage(text: string | null): void {
  showStatus(message, text)
}

function setConnected(connected: boolean): void {
  gameView.setConnected(connected)
  savePanel.setConnected(connected)
}

function showPushedGame(pushed: GameSnapshot): void {
  if (pushed.gameId === gameView.game?.gameId)
    gameView.render(pushed)
}

function handleConnectionLost(): void {
  setConnected(false)
  unsavedProgress.markSaved(gameView.game)
  showMessage('Lost the connection to the server. Reload the page to start a new game.')
}

// Runs a hub call and draws the state it returns; errors are shown under the buttons
async function send(action: () => Promise<GameSnapshot>): Promise<void> {
  try {
    gameView.render(await action())
    showMessage(null)
  } catch (error) {
    showMessage(errorText(error))
  }
}

function addAnimal(speciesId: string): void {
  if (gameView.isConnected)
    void send(() => game.addAnimal(speciesId))
}

async function confirmLeave(): Promise<boolean> {
  if (!unsavedProgress.existsIn(gameView.game))
    return true

  return leaveDialog.ask()
}

function showSignedIn(email: string): void {
  userMenu.showSignedIn(email)

  if (gameView.isConnected)
    showMessage(null)

  void savePanel.showSignedIn()
}

function showSignedOut(): void {
  userMenu.showSignedOut()
  savePanel.showSignedOut()
}

function handleExpiredLogin(): void {
  showSignedOut()
  showMessage('Your login expired. Log in again to save this game.')
}

async function signOut(): Promise<void> {
  const canLeave = await confirmLeave()

  if (!canLeave)
    return

  try {
    await logout()
    showSignedOut()

    if (gameView.isConnected)
      await send(() => game.createGame())
  } catch (error) {
    showMessage(errorText(error))
  }
}

async function restoreSignIn(): Promise<void> {
  try {
    const user = await getCurrentUser()

    if (user)
      showSignedIn(user.email)
  } catch {
    // Server not reachable: stay signed out
  }
}

startButton.addEventListener('click', () => void send(() => game.start()))
pauseButton.addEventListener('click', () => void send(() => game.pause()))

document.addEventListener('keydown', (event) => {
  if (event.ctrlKey || event.metaKey || event.altKey)
    return

  if (event.target instanceof HTMLInputElement)
    return

  const match = species.find((descriptor) => descriptor.key.toLowerCase() === event.key.toLowerCase())

  if (match)
    addAnimal(match.id)
})

window.addEventListener('beforeunload', (event) => {
  if (unsavedProgress.existsIn(gameView.game))
    event.preventDefault()
})

async function startUp(): Promise<void> {
  try {
    species = await fetchSpecies()
    gameView.showSpecies(species, addAnimal)

    await game.connect()
    setConnected(true)
    gameView.render(await game.createGame())
  } catch (error) {
    setConnected(false)
    showMessage(`Cannot reach Savanna.API (${errorText(error)}). Is it running?`)
  }
}

void restoreSignIn()
void startUp()
