import Menu from 'bootstrap/js/dist/menu.js'

// Time the pointer may spend outside the button before the menu closes, so it can cross the gap to the menu
const HideDelayMs = 200

interface UserMenuElements {
  signInButton: HTMLButtonElement
  userMenu: HTMLElement
  userMenuButton: HTMLButtonElement
  logoutButton: HTMLButtonElement
}

// The top-right corner: a "Sign up / Log in" button when signed out,
// the user's email with a Log out menu on hover when signed in
export class UserMenu {
  private readonly menu: Menu
  private readonly elements: UserMenuElements
  private hideTimer: number | undefined

  constructor(elements: UserMenuElements, onSignInClick: () => void, onLogoutClick: () => void) {
    this.elements = elements
    this.menu = Menu.getOrCreateInstance(elements.userMenuButton, { placement: 'bottom-end' })

    elements.signInButton.addEventListener('click', onSignInClick)
    elements.logoutButton.addEventListener('click', () => {
      void this.menu.hide()
      onLogoutClick()
    })

    // Opens on hover; a click also opens it, for touch screens that have no hover
    elements.userMenu.addEventListener('mouseenter', () => this.show())
    elements.userMenu.addEventListener('mouseleave', () => this.hideSoon())
    elements.userMenuButton.addEventListener('click', () => this.show())
  }

  showSignedIn(email: string): void {
    this.elements.userMenuButton.textContent = email
    this.elements.signInButton.classList.add('d-none')
    this.elements.userMenu.classList.remove('d-none')
  }

  showSignedOut(): void {
    void this.menu.hide()
    this.elements.userMenu.classList.add('d-none')
    this.elements.signInButton.classList.remove('d-none')
  }

  private show(): void {
    window.clearTimeout(this.hideTimer)
    void this.menu.show()
  }

  private hideSoon(): void {
    window.clearTimeout(this.hideTimer)
    this.hideTimer = window.setTimeout(() => void this.menu.hide(), HideDelayMs)
  }
}
