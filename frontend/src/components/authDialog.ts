import Dialog from 'bootstrap/js/dist/dialog.js'
import { login, register } from '../services/authApi.ts'

type View = 'login' | 'register'

interface AuthDialogElements {
  dialog: HTMLDialogElement
  title: HTMLElement
  loginForm: HTMLFormElement
  registerForm: HTMLFormElement
  loginMessage: HTMLElement
  registerMessage: HTMLElement
  showRegister: HTMLButtonElement
  showLogin: HTMLButtonElement
}

// The login / create account modal. Both views live in one Bootstrap dialog and swap in place:
// creating an account returns to the login view with the email already filled in
export class AuthDialog {
  private readonly dialog: Dialog
  private readonly elements: AuthDialogElements
  private readonly onSignedIn: (email: string) => void

  constructor(elements: AuthDialogElements, onSignedIn: (email: string) => void) {
    this.elements = elements
    this.onSignedIn = onSignedIn
    this.dialog = Dialog.getOrCreateInstance(elements.dialog)

    elements.showRegister.addEventListener('click', () => this.switchTo('register'))
    elements.showLogin.addEventListener('click', () => this.switchTo('login'))
    elements.loginForm.addEventListener('submit', (event) => void this.submitLogin(event))
    elements.registerForm.addEventListener('submit', (event) => void this.submitRegister(event))
  }

  open(): void {
    this.switchTo('login')
    void this.dialog.show()
  }

  private switchTo(view: View, message?: string): void {
    const { title, loginForm, registerForm, loginMessage, registerMessage } = this.elements
    const isLogin = view === 'login'

    title.textContent = isLogin ? 'Log in' : 'Create new account'
    loginForm.classList.toggle('d-none', !isLogin)
    registerForm.classList.toggle('d-none', isLogin)

    showMessage(loginMessage, isLogin ? message : undefined, 'success')
    showMessage(registerMessage, undefined)

    const form = isLogin ? loginForm : registerForm
    const firstEmpty = Array.from(form.querySelectorAll('input')).find((input) => input.value === '')
    ;(firstEmpty ?? form.querySelector('input'))?.focus()
  }

  private async submitLogin(event: SubmitEvent): Promise<void> {
    event.preventDefault()
    const { loginForm, loginMessage } = this.elements
    const { email, password } = readCredentials(loginForm)

    await this.whileBusy(loginForm, async () => {
      try {
        await login(email, password)
        loginForm.reset()
        await this.dialog.hide()
        this.onSignedIn(email)
      } catch (error) {
        showMessage(loginMessage, errorText(error), 'danger')
      }
    })
  }

  private async submitRegister(event: SubmitEvent): Promise<void> {
    event.preventDefault()
    const { registerForm, registerMessage, loginForm } = this.elements
    const { email, password } = readCredentials(registerForm)

    let created = false
    await this.whileBusy(registerForm, async () => {
      try {
        await register(email, password)
        created = true
      } catch (error) {
        showMessage(registerMessage, errorText(error), 'danger')
      }
    })

    // Switch after the form is enabled again, so the password field can take focus
    if (created) {
      registerForm.reset()
      loginForm.reset()
      inputNamed(loginForm, 'email').value = email
      this.switchTo('login', 'Account created. Enter your password to log in.')
    }
  }

  // Disables the form while the request runs, so it cannot be sent twice
  private async whileBusy(form: HTMLFormElement, action: () => Promise<void>): Promise<void> {
    const fields = form.querySelectorAll<HTMLInputElement | HTMLButtonElement>('input, button')
    fields.forEach((field) => (field.disabled = true))
    try {
      await action()
    } finally {
      fields.forEach((field) => (field.disabled = false))
    }
  }
}

function inputNamed(form: HTMLFormElement, name: string): HTMLInputElement {
  return form.elements.namedItem(name) as HTMLInputElement
}

function readCredentials(form: HTMLFormElement): { email: string; password: string } {
  return { email: inputNamed(form, 'email').value.trim(), password: inputNamed(form, 'password').value }
}

function showMessage(element: HTMLElement, text: string | undefined, tone: 'success' | 'danger' = 'danger'): void {
  element.textContent = text ?? ''
  element.classList.toggle('d-none', !text)
  element.classList.toggle('fg-success', tone === 'success')
  element.classList.toggle('fg-danger', tone === 'danger')
}

function errorText(error: unknown): string {
  return error instanceof Error ? error.message : String(error)
}
 