import { Component, inject, signal } from '@angular/core';
import { FormControl, ReactiveFormsModule } from '@angular/forms';
import { RouterLink } from '@angular/router';
import { MatButtonModule } from '@angular/material/button';
import { MatFormFieldModule } from '@angular/material/form-field';
import { MatInputModule } from '@angular/material/input';
import { MatSelectModule } from '@angular/material/select';
import { ApiService } from '../core/api.service';
import { AuthService } from '../core/auth.service';
import { TournamentListItem } from '../core/models';
import { chipClass, disciplineLabel, formatLabel, statusLabel } from '../core/labels';

@Component({
  selector: 'app-tournaments',
  imports: [ReactiveFormsModule, RouterLink, MatButtonModule, MatFormFieldModule, MatInputModule, MatSelectModule],
  template: `
    <section class="page">
      <div class="page-head">
        <div>
          <h1>Giải đấu</h1>
          <p class="muted">Mỗi giải giữ luật riêng và danh sách đăng ký riêng. Điểm bảng dùng để xếp hạng trong giải. Điểm cá nhân cộng trừ theo danh mục hạng: cùng hạng, thắng người hạng cao hơn, hoặc thắng người hạng thấp hơn.</p>
        </div>
        @if (auth.canWrite()) { <a mat-flat-button color="primary" routerLink="/manage/tournaments/new">Tạo giải</a> }
      </div>
      <div class="row">
        <mat-form-field class="grow" appearance="outline">
          <mat-label>Tìm theo tên, mã, địa điểm</mat-label>
          <input matInput [formControl]="search" (keyup.enter)="load()">
        </mat-form-field>
        <mat-form-field appearance="outline">
          <mat-label>Trạng thái</mat-label>
          <mat-select [formControl]="status" (selectionChange)="load()">
            <mat-option value="">Tất cả</mat-option>
            @for (item of statuses; track item) { <mat-option [value]="item">{{ statusLabel[item] }}</mat-option> }
          </mat-select>
        </mat-form-field>
        <button mat-stroked-button type="button" (click)="load()">Lọc</button>
      </div>
      <div class="cards">
        @for (item of items(); track item.id) {
          <a class="event" [routerLink]="['/manage/tournaments', item.id]">
            <span [class]="chip(item.status)">{{ statusLabel[item.status] }}</span>
            <h2>{{ item.name }}</h2>
            <p>{{ item.code }} · {{ disciplineLabel[item.discipline] }} · {{ formatLabel[item.format] }}</p>
            <p class="muted">{{ item.venue }} · {{ item.startDate }} → {{ item.endDate }}</p>
            <p>{{ item.occupied }}/{{ item.maxPlayers }} suất · {{ item.pending }} chờ · {{ item.waitlisted }} danh sách chờ</p>
          </a>
        } @empty { <p class="muted">Chưa có giải phù hợp.</p> }
      </div>
    </section>
  `,
})
export class TournamentsComponent {
  readonly auth = inject(AuthService);
  private readonly api = inject(ApiService);
  readonly search = new FormControl('', { nonNullable: true });
  readonly status = new FormControl('', { nonNullable: true });
  readonly items = signal<TournamentListItem[]>([]);
  readonly statuses = ['Draft', 'RegistrationOpen', 'RegistrationClosed', 'InProgress', 'Completed', 'Cancelled'];
  readonly statusLabel = statusLabel;
  readonly disciplineLabel = disciplineLabel;
  readonly formatLabel = formatLabel;
  readonly chip = chipClass;

  constructor() { this.load(); }

  load(): void {
    this.api.tournaments(this.search.value, this.status.value).subscribe(page => this.items.set(page.items));
  }
}
