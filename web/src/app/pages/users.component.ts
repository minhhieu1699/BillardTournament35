import { Component, inject, signal } from '@angular/core';
import { FormBuilder, ReactiveFormsModule, Validators } from '@angular/forms';
import { MatButtonModule } from '@angular/material/button';
import { MatCheckboxModule } from '@angular/material/checkbox';
import { MatFormFieldModule } from '@angular/material/form-field';
import { MatInputModule } from '@angular/material/input';
import { MatSnackBar, MatSnackBarModule } from '@angular/material/snack-bar';
import { ApiService } from '../core/api.service';
import { AppUser, errorText } from '../core/models';
import { roleLabel } from '../core/labels';
import { FormDialogComponent } from '../form-dialog.component';

@Component({
  selector: 'app-users',
  imports: [ReactiveFormsModule, MatButtonModule, MatCheckboxModule, MatFormFieldModule, MatInputModule, MatSnackBarModule, FormDialogComponent],
  template: `
    <section class="page">
      <div class="page-head">
        <div>
          <h1>Tài khoản</h1>
          <p class="muted">Bốn vai trò: quản trị hệ thống, ban tổ chức, trọng tài, người xem.</p>
        </div>
        <button mat-flat-button color="primary" type="button" (click)="start()">Tạo tài khoản</button>
      </div>
      @if (editing()) {
        <app-form-dialog [title]="editingId ? 'Sửa tài khoản' : 'Tạo tài khoản'" (closed)="editing.set(false)">
          <form class="form-grid" [formGroup]="form" (ngSubmit)="save()">
            @if (!editingId) {
              <mat-form-field appearance="outline"><mat-label>Email</mat-label><input matInput formControlName="email"></mat-form-field>
              <mat-form-field appearance="outline"><mat-label>Mật khẩu</mat-label><input matInput type="password" formControlName="password"></mat-form-field>
            }
            <mat-form-field appearance="outline"><mat-label>Họ tên</mat-label><input matInput formControlName="fullName"></mat-form-field>
            <mat-form-field appearance="outline"><mat-label>Điện thoại</mat-label><input matInput formControlName="phone"></mat-form-field>
            <mat-checkbox formControlName="isActive">Đang hoạt động</mat-checkbox>
            <div class="span-2 row">
              @for (role of roles; track role) {
                <mat-checkbox [checked]="selected().includes(role)" (change)="toggle(role)">{{ roleLabel[role] }}</mat-checkbox>
              }
            </div>
            <div class="span-2 actions">
              <button mat-flat-button color="primary" type="submit">Lưu</button>
              <button mat-button type="button" (click)="editing.set(false)">Đóng</button>
            </div>
          </form>
        </app-form-dialog>
      }
      <div class="panel">
        <table>
          <thead><tr><th>Tên</th><th>Email</th><th>Vai trò</th><th>Trạng thái</th><th class="actions">Thao tác</th></tr></thead>
          <tbody>
            @for (user of items(); track user.id) {
              <tr>
                <td>{{ user.fullName }}</td>
                <td>{{ user.email }}</td>
                <td>{{ roleNames(user) }}</td>
                <td>{{ user.isActive ? 'Hoạt động' : 'Đã khóa' }}</td>
                <td class="actions"><button mat-button type="button" (click)="edit(user)">Sửa</button></td>
              </tr>
            }
          </tbody>
        </table>
      </div>
    </section>
  `,
})
export class UsersComponent {
  private readonly api = inject(ApiService);
  private readonly snack = inject(MatSnackBar);
  readonly items = signal<AppUser[]>([]);
  readonly editing = signal(false);
  readonly selected = signal<string[]>(['TournamentAdmin']);
  readonly roles = Object.keys(roleLabel);
  readonly roleLabel = roleLabel;
  readonly form = inject(FormBuilder).nonNullable.group({
    email: ['', Validators.email],
    password: [''],
    fullName: ['', Validators.required],
    phone: [''],
    isActive: [true],
  });
  editingId?: string;

  constructor() { this.load(); }

  load(): void { this.api.users().subscribe(value => this.items.set(value)); }

  roleNames(user: AppUser): string {
    return user.roles.map(role => this.roleLabel[role] ?? role).join(', ');
  }

  start(): void {
    this.editingId = undefined;
    this.selected.set(['TournamentAdmin']);
    this.form.reset({ email: '', password: '', fullName: '', phone: '', isActive: true });
    this.editing.set(true);
  }

  edit(user: AppUser): void {
    this.editingId = user.id;
    this.selected.set([...user.roles]);
    this.form.patchValue({ fullName: user.fullName, phone: user.phone ?? '', isActive: user.isActive, email: user.email, password: '' });
    this.editing.set(true);
  }

  toggle(role: string): void {
    this.selected.update(list => list.includes(role) ? list.filter(item => item !== role) : [...list, role]);
  }

  save(): void {
    const raw = this.form.getRawValue();
    const roles = this.selected();
    const request = this.editingId
      ? this.api.saveUser({ fullName: raw.fullName, phone: raw.phone || null, isActive: raw.isActive, roles }, this.editingId)
      : this.api.saveUser({ email: raw.email, password: raw.password, fullName: raw.fullName, phone: raw.phone || null, isActive: raw.isActive, roles });
    request.subscribe({
      next: () => { this.editing.set(false); this.load(); },
      error: err => this.snack.open(errorText(err), 'Đóng', { duration: 4000 }),
    });
  }
}
