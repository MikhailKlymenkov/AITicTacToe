import { Component, ElementRef, input, output, viewChild } from '@angular/core';

/** Modal yes/no dialog on the native <dialog> element (focus trap, Esc to cancel). Call `open()` to show it. */
@Component({
  selector: 'app-confirm-dialog',
  templateUrl: './confirm-dialog.html',
  styleUrl: './confirm-dialog.scss',
})
export class ConfirmDialog {
  readonly heading = input.required<string>();
  readonly message = input('');
  readonly confirmLabel = input('OK');
  readonly cancelLabel = input('Cancel');
  readonly confirmed = output<void>();

  private readonly dialog = viewChild.required<ElementRef<HTMLDialogElement>>('dialog');

  open(): void {
    this.dialog().nativeElement.showModal();
  }

  protected close(confirmed: boolean): void {
    this.dialog().nativeElement.close();
    if (confirmed) this.confirmed.emit();
  }

  /** A click on the backdrop lands on the <dialog> element itself; treat it as cancel. */
  protected onDialogClick(event: MouseEvent): void {
    if (event.target === event.currentTarget) this.close(false);
  }
}
