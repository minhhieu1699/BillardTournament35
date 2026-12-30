import { Component, HostListener, input, output } from '@angular/core';

@Component({
  selector: 'app-form-dialog',
  template: `
    <div class="history-backdrop" (click)="closed.emit()">
      <section class="history-dialog form-dialog" role="dialog" aria-modal="true" [attr.aria-label]="title()" (click)="$event.stopPropagation()">
        <header>
          <h2>{{ title() }}</h2>
          <button type="button" (click)="closed.emit()">Đóng</button>
        </header>
        <ng-content />
      </section>
    </div>
  `,
})
export class FormDialogComponent {
  readonly title = input.required<string>();
  readonly closed = output<void>();

  @HostListener('document:keydown.escape')
  closeOnEscape(): void {
    this.closed.emit();
  }
}
