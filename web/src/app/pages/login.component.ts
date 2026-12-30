import { Component, inject, signal } from '@angular/core';
import { FormBuilder, ReactiveFormsModule, Validators } from '@angular/forms';
import { Router, RouterLink } from '@angular/router';
import { MatButtonModule } from '@angular/material/button';
import { MatFormFieldModule } from '@angular/material/form-field';
import { MatInputModule } from '@angular/material/input';
import { AuthService } from '../core/auth.service';
import { errorText } from '../core/models';

@Component({
  selector: 'app-login',
  imports: [ReactiveFormsModule, RouterLink, MatFormFieldModule, MatInputModule, MatButtonModule],
  template: `
    <div class="login-wrap">
      <section class="login-brand">
        <div>
          <h1>CUE</h1>
          <p>Bàn điều khiển cho ban tổ chức giải bi-a: danh sách cơ thủ, đăng ký và vòng đời giải đấu.</p>
        </div>
      </section>
      <section class="login-card">
        <form [formGroup]="form" (ngSubmit)="submit()">
          <h2>Đăng nhập</h2>
          <mat-form-field appearance="outline">
            <mat-label>Email</mat-label>
            <input matInput type="email" formControlName="email" autocomplete="username">
          </mat-form-field>
          <mat-form-field appearance="outline">
            <mat-label>Mật khẩu</mat-label>
            <input matInput type="password" formControlName="password" autocomplete="current-password">
          </mat-form-field>
          @if (error()) { <p class="chip chip-bad">{{ error() }}</p> }
          <button mat-flat-button color="primary" type="submit" [disabled]="form.invalid || busy()">Vào bàn</button>
          <a routerLink="/">Xem trang công khai</a>
        </form>
      </section>
    </div>
  `,
})
export class LoginComponent {
  private readonly auth = inject(AuthService);
  private readonly router = inject(Router);
  readonly form = inject(FormBuilder).nonNullable.group({
    email: ['admin@billiards.local', [Validators.required, Validators.email]],
    password: ['Admin123!', Validators.required],
  });
  readonly error = signal('');
  readonly busy = signal(false);

  submit(): void {
    if (this.form.invalid) return;
    this.busy.set(true);
    this.error.set('');
    const { email, password } = this.form.getRawValue();
    this.auth.login(email, password).subscribe({
      next: () => void this.router.navigateByUrl('/manage'),
      error: err => {
        this.error.set(errorText(err));
        this.busy.set(false);
      },
    });
  }
}
