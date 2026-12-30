import { Component, inject, signal } from '@angular/core';
import { FormBuilder, ReactiveFormsModule, Validators } from '@angular/forms';
import { MatButtonModule } from '@angular/material/button';
import { MatFormFieldModule } from '@angular/material/form-field';
import { MatInputModule } from '@angular/material/input';
import { MatSelectModule } from '@angular/material/select';
import { MatSnackBar, MatSnackBarModule } from '@angular/material/snack-bar';
import { ApiService } from '../core/api.service';
import { AuthService } from '../core/auth.service';
import { Club, Player, RankLevelConfig, RatingHistoryItem, errorText } from '../core/models';
import { chipClass, statusLabel } from '../core/labels';
import { FormDialogComponent } from '../form-dialog.component';
import { HistoryTournament, PlayerHistoryDialogComponent } from '../player-history-dialog.component';

@Component({
  selector: 'app-players',
  imports: [ReactiveFormsModule, MatButtonModule, MatFormFieldModule, MatInputModule, MatSelectModule, MatSnackBarModule, PlayerHistoryDialogComponent, FormDialogComponent],
  template: `
    <section class="page">
      <div class="page-head">
        <div>
          <h1>Cơ thủ</h1>
          <p class="muted">Danh bạ dùng chung. Một số điện thoại là một cơ thủ, có thể vào nhiều giải.</p>
        </div>
        @if (auth.canWrite()) {
          <div class="actions">
            <button mat-stroked-button type="button" (click)="clubOpen.set(true)">Thêm CLB</button>
            <button mat-flat-button color="primary" type="button" (click)="startCreate()">Thêm cơ thủ</button>
          </div>
        }
      </div>
      <div class="row">
        <mat-form-field class="grow" appearance="outline">
          <mat-label>Tên, số điện thoại, câu lạc bộ</mat-label>
          <input matInput [formControl]="search" (keyup.enter)="load()">
        </mat-form-field>
        <mat-form-field appearance="outline">
          <mat-label>Cấp độ</mat-label>
          <mat-select [formControl]="rank" (selectionChange)="load()">
            <mat-option value="">Tất cả</mat-option>
            @for (item of ranks(); track item.id) { <mat-option [value]="item.code">{{ item.name }}</mat-option> }
          </mat-select>
        </mat-form-field>
      </div>
      @if (clubOpen()) {
        <app-form-dialog title="Thêm câu lạc bộ" (closed)="clubOpen.set(false)">
          <form class="form-grid" [formGroup]="clubForm" (ngSubmit)="addClub()">
            <mat-form-field appearance="outline"><mat-label>Câu lạc bộ mới</mat-label><input matInput formControlName="name"></mat-form-field>
            <mat-form-field appearance="outline"><mat-label>Thành phố</mat-label><input matInput formControlName="city"></mat-form-field>
            <div class="span-2 actions">
              <button mat-flat-button color="primary" type="submit">Lưu</button>
              <button mat-button type="button" (click)="clubOpen.set(false)">Đóng</button>
            </div>
          </form>
        </app-form-dialog>
      }
      @if (editing()) {
        <app-form-dialog [title]="editingId ? 'Sửa cơ thủ' : 'Thêm cơ thủ'" (closed)="editing.set(false)">
          <form class="form-grid" [formGroup]="form" (ngSubmit)="save()">
            <mat-form-field appearance="outline"><mat-label>Họ tên</mat-label><input matInput formControlName="fullName"></mat-form-field>
            <mat-form-field appearance="outline"><mat-label>Số điện thoại</mat-label><input matInput formControlName="phone"></mat-form-field>
            <mat-form-field appearance="outline"><mat-label>Ngày sinh</mat-label><input matInput type="date" formControlName="dateOfBirth"></mat-form-field>
            <mat-form-field appearance="outline">
              <mat-label>Câu lạc bộ</mat-label>
              <mat-select formControlName="clubId">
                <mat-option value="">Chưa có</mat-option>
                @for (club of clubs(); track club.id) { <mat-option [value]="club.id">{{ club.name }}</mat-option> }
              </mat-select>
            </mat-form-field>
            <mat-form-field appearance="outline">
              <mat-label>Cấp độ</mat-label>
              <mat-select formControlName="rankLevel">
                @for (item of ranks(); track item.id) { <mat-option [value]="item.code">{{ item.name }}</mat-option> }
              </mat-select>
            </mat-form-field>
            <mat-form-field appearance="outline"><mat-label>Địa chỉ</mat-label><input matInput formControlName="address"></mat-form-field>
            <mat-form-field appearance="outline" class="span-2"><mat-label>Danh hiệu, mỗi dòng một mục, có thể kèm năm</mat-label><textarea matInput rows="2" formControlName="titles" placeholder="Vô địch CLB 2024"></textarea></mat-form-field>
            <div class="span-2 actions">
              <button mat-flat-button color="primary" type="submit">Lưu</button>
              <button mat-button type="button" (click)="editing.set(false)">Đóng</button>
            </div>
          </form>
        </app-form-dialog>
      }
      <div class="panel">
        <table>
          <thead><tr><th>Mã</th><th>Cơ thủ</th><th>Liên hệ</th><th>Cấp độ</th><th>Hạng</th><th class="num">Điểm</th><th class="num">Giải</th><th class="actions">Thao tác</th></tr></thead>
          <tbody>
            @for (player of items(); track player.id) {
              <tr>
                <td>{{ player.code }}</td>
                <td>{{ player.fullName }}<br><span class="muted">{{ player.clubName }}</span></td>
                <td>{{ player.phone }}</td>
                <td>{{ levelName(player.rankLevel) }}</td>
                <td>{{ player.scoreRank }}</td>
                <td class="num">{{ player.rating }}</td>
                <td class="num">{{ player.tournamentsJoined }}</td>
                <td class="actions">
                  <button mat-button type="button" (click)="showHistory(player)">Lịch sử</button>
                  @if (auth.canWrite()) {
                    <button mat-button type="button" (click)="edit(player)">Sửa</button>
                    <button mat-button type="button" (click)="remove(player)">Xóa</button>
                  }
                </td>
              </tr>
            } @empty { <tr><td colspan="8" class="muted">Chưa có cơ thủ.</td></tr> }
          </tbody>
        </table>
      </div>
      @if (historyPlayer(); as player) {
        <app-player-history-dialog
          [playerName]="player.fullName"
          [history]="ratingHistory()"
          [joined]="joined()"
          (closed)="historyPlayer.set(null)" />
      }
    </section>
  `,
})
export class PlayersComponent {
  readonly auth = inject(AuthService);
  private readonly api = inject(ApiService);
  private readonly snack = inject(MatSnackBar);
  readonly items = signal<Player[]>([]);
  readonly clubs = signal<Club[]>([]);
  readonly ranks = signal<RankLevelConfig[]>([]);
  readonly editing = signal(false);
  readonly clubOpen = signal(false);
  readonly historyPlayer = signal<Player | null>(null);
  readonly joined = signal<HistoryTournament[]>([]);
  readonly ratingHistory = signal<RatingHistoryItem[]>([]);
  readonly search = inject(FormBuilder).nonNullable.control('');
  readonly rank = inject(FormBuilder).nonNullable.control('');
  readonly clubForm = inject(FormBuilder).nonNullable.group({ name: ['', Validators.required], city: [''] });
  readonly form = inject(FormBuilder).nonNullable.group({
    id: [''],
    version: [0],
    fullName: ['', Validators.required],
    phone: ['', Validators.required],
    dateOfBirth: [''],
    clubId: [''],
    rankLevel: ['Beginner', Validators.required],
    address: [''],
    titles: [''],
  });
  readonly statusLabel = statusLabel;
  readonly chip = chipClass;
  editingId?: string;

  constructor() {
    this.load();
    this.api.clubs().subscribe(value => this.clubs.set(value));
    this.api.rankLevels().subscribe(value => this.ranks.set(value));
  }

  levelName(code: string): string {
    return this.ranks().find(item => item.code === code)?.name ?? code;
  }

  load(): void {
    this.api.players(this.search.value, this.rank.value).subscribe(page => this.items.set(page.items));
  }

  startCreate(): void {
    this.editingId = undefined;
    this.form.reset({ rankLevel: 'Beginner', clubId: '', version: 0, id: '', fullName: '', phone: '', dateOfBirth: '', address: '', titles: '' });
    this.editing.set(true);
  }

  edit(player: Player): void {
    this.editingId = player.id;
    this.form.patchValue({
      ...player,
      clubId: player.clubId ?? '',
      dateOfBirth: player.dateOfBirth ?? '',
      address: player.address ?? '',
      titles: player.titles.map(item => item.year ? `${item.title} ${item.year}` : item.title).join('\n'),
    });
    this.editing.set(true);
  }

  save(): void {
    const raw = this.form.getRawValue();
    const titles = raw.titles.split('\n').map(line => line.trim()).filter(Boolean).map(line => {
      const match = line.match(/^(.*?)(?:\s+(\d{4}))$/);
      return match ? { title: match[1].trim(), year: Number(match[2]) } : { title: line, year: null };
    });
    const body = {
      fullName: raw.fullName,
      phone: raw.phone,
      dateOfBirth: raw.dateOfBirth || null,
      address: raw.address || null,
      clubId: raw.clubId || null,
      rankLevel: raw.rankLevel,
      avatarUrl: null,
      titles,
      version: this.editingId ? raw.version : null,
    };
    this.api.savePlayer(body, this.editingId).subscribe({
      next: () => { this.editing.set(false); this.load(); },
      error: err => this.snack.open(errorText(err), 'Đóng', { duration: 4000 }),
    });
  }

  remove(player: Player): void {
    this.api.deletePlayer(player.id).subscribe({
      next: () => this.load(),
      error: err => this.snack.open(errorText(err), 'Đóng', { duration: 4000 }),
    });
  }

  addClub(): void {
    const { name, city } = this.clubForm.getRawValue();
    this.api.saveClub(name, city).subscribe({
      next: () => { this.clubForm.reset(); this.clubOpen.set(false); this.api.clubs().subscribe(value => this.clubs.set(value)); },
      error: err => this.snack.open(errorText(err), 'Đóng', { duration: 4000 }),
    });
  }

  showHistory(player: Player): void {
    this.historyPlayer.set(player);
    this.joined.set([]);
    this.ratingHistory.set([]);
    this.api.history(player.id).subscribe(value => this.joined.set(value.map(row => ({ id: row.tournamentId, name: row.tournamentName, date: row.startDate }))));
    this.api.ratingHistory(player.id).subscribe(value => this.ratingHistory.set(value));
  }
}
