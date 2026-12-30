import Dialog from 'bootstrap/js/dist/dialog.js'

interface ConfirmDialogElements {
  dialog: HTMLDialogElement
  proceedButton: HTMLButtonElement
}

export class ConfirmDialog {
  private readonly dialog: Dialog
  private answer: ((proceed: boolean) => void) | null = null

  constructor(elements: ConfirmDialogElements) {
    this.dialog = Dialog.getOrCreateInstance(elements.dialog)

    elements.proceedButton.addEventListener('click', () => {
      this.settle(true)
      void this.dialog.hide()
    })
    // Every other way of closing the dialog counts as Cancel
    elements.dialog.addEventListener('hidden.bs.dialog', () => this.settle(false))
  }

  ask(): Promise<boolean> {
    this.settle(false)

    return new Promise((resolve) => {
      this.answer = resolve
      void this.dialog.show()
    })
  }

  private settle(proceed: boolean): void {
    this.answer?.(proceed)
    this.answer = null
  }
}
