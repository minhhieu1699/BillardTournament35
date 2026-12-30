import { Component, inject, signal } from '@angular/core';
import { FormBuilder, ReactiveFormsModule, Validators } from '@angular/forms';
import { ActivatedRoute, RouterLink } from '@angular/router';
import { MatButtonModule } from '@angular/material/button';
import { MatFormFieldModule } from '@angular/material/form-field';
import { MatInputModule } from '@angular/material/input';
import { ApiService } from '../core/api.service';
import { MatchItem, PublicPlayerRating, PublicTournament, StandingRow, errorText } from '../core/models';
import { chipClass, disciplineLabel, formatLabel, matchStatusLabel, statusLabel } from '../core/labels';

@Component({
  selector: 'app-public-list',
  imports: [RouterLink, MatButtonModule],
  template: `
    <section class="page">
      <div class="page-head">
        <div>
          <h1>Giải đang công khai</h1>
          <p class="muted">Người xem không cần tài khoản.</p>
        </div>
        <a mat-button routerLink="/login">Ban tổ chức</a>
      </div>
      <div class="cards">
        @for (item of items(); track item.id) {
          <a class="event" [routerLink]="['/live', item.id]">
            <span [class]="chip(item.status)">{{ statusLabel[item.status] }}</span>
            <h2>{{ item.name }}</h2>
            <p>{{ disciplineLabel[item.discipline] }} · {{ formatLabel[item.format] }}</p>
            <p class="muted">{{ item.venue }} · {{ item.startDate }} · {{ item.occupied }}/{{ item.maxPlayers }} suất</p>
          </a>
        } @empty { <p class="muted">Chưa có giải công khai.</p> }
      </div>
      <article class="panel">
        <h2>Điểm cá nhân</h2>
        <p class="muted">Hạng A–H tính từ điểm xếp hạng hiện tại. Công thức đang dùng là bản tạm.</p>
        <table>
          <thead><tr><th>Cơ thủ</th><th>CLB</th><th>Hạng</th><th class="num">Điểm</th><th class="num">Trận đã tính</th></tr></thead>
          <tbody>
            @for (player of ratings(); track player.id) {
              <tr>
                <td>{{ player.fullName }} <span class="muted">{{ player.code }}</span></td>
                <td>{{ player.clubName }}</td>
                <td>{{ player.scoreRank }}</td>
                <td class="num">{{ player.rating }}</td>
                <td class="num">{{ player.matchesPlayed }}</td>
              </tr>
            } @empty { <tr><td colspan="5" class="muted">Chưa có cơ thủ.</td></tr> }
          </tbody>
        </table>
      </article>
    </section>
  `,
})
export class PublicListComponent {
  private readonly api = inject(ApiService);
  readonly items = signal<PublicTournament[]>([]);
  readonly ratings = signal<PublicPlayerRating[]>([]);
  readonly statusLabel = statusLabel;
  readonly disciplineLabel = disciplineLabel;
  readonly formatLabel = formatLabel;
  readonly chip = chipClass;
  constructor() {
    this.api.publicTournaments().subscribe(value => this.items.set(value));
    this.api.publicRatings().subscribe(value => this.ratings.set(value));
  }
}

@Component({
  selector: 'app-public-detail',
  imports: [ReactiveFormsModule, RouterLink, MatButtonModule, MatFormFieldModule, MatInputModule],
  template: `
    @if (item(); as tournament) {
      <section class="page">
        <a routerLink="/live">Tất cả giải</a>
        <h1>{{ tournament.name }}</h1>
        <p>{{ tournament.organizer }} · {{ tournament.venue }} · {{ tournament.startDate }} → {{ tournament.endDate }}</p>
        <p>{{ disciplineLabel[tournament.discipline] }} · {{ formatLabel[tournament.format] }} · {{ tournament.occupied }}/{{ tournament.maxPlayers }} suất · {{ tournament.waitlisted }} đang chờ</p>
        <p class="muted">{{ tournament.lawText }}</p>
        @if (tournament.status === 'RegistrationOpen') {
          <form class="panel form-grid" [formGroup]="form" (ngSubmit)="submit()">
            <h2 class="span-2">Đăng ký tham gia</h2>
            <mat-form-field appearance="outline"><mat-label>Họ tên</mat-label><input matInput formControlName="fullName"></mat-form-field>
            <mat-form-field appearance="outline"><mat-label>Số điện thoại</mat-label><input matInput formControlName="phone"></mat-form-field>
            <mat-form-field appearance="outline"><mat-label>Câu lạc bộ</mat-label><input matInput formControlName="clubName"></mat-form-field>
            <mat-form-field appearance="outline"><mat-label>Địa chỉ</mat-label><input matInput formControlName="address"></mat-form-field>
            <div class="span-2">
              <button mat-flat-button color="primary" type="submit" [disabled]="form.invalid">Gửi đăng ký</button>
              @if (message()) { <p>{{ message() }}</p> }
            </div>
          </form>
        } @else {
          <p>Giải chưa mở đăng ký công khai.</p>
        }
        <article class="panel">
          <h2>Bảng xếp hạng</h2>
          <table>
            <thead><tr><th class="num">#</th><th>Cơ thủ</th><th>Hạng</th><th class="num">Điểm cá nhân</th><th class="num">Trận</th><th class="num">T-H-B</th><th class="num">Frame</th><th class="num">Điểm bảng</th></tr></thead>
            <tbody>
              @for (row of standings(); track row.playerId) {
                <tr>
                  <td class="num">{{ row.place }}</td>
                  <td>{{ row.playerName }}</td>
                  <td>{{ row.scoreRank }}</td>
                  <td class="num">{{ row.rating }}</td>
                  <td class="num">{{ row.played }}</td>
                  <td class="num">{{ row.wins }}-{{ row.draws }}-{{ row.losses }}</td>
                  <td class="num">{{ row.framesWon }}-{{ row.framesLost }}</td>
                  <td class="num">{{ row.tablePoints }}</td>
                </tr>
              } @empty { <tr><td colspan="8" class="muted">Chưa có bảng xếp hạng.</td></tr> }
            </tbody>
          </table>
        </article>
        <article class="panel">
          <h2>Kết quả trận</h2>
          <table>
            <thead><tr><th class="num">Vòng</th><th>Cặp đấu</th><th class="num">Tỷ số</th><th class="num">Đổi điểm</th><th>Trạng thái</th></tr></thead>
            <tbody>
              @for (match of matches(); track match.id) {
                <tr>
                  <td class="num">{{ match.roundNumber }}</td>
                  <td>{{ match.playerAName }} ({{ match.playerARank }}) — {{ match.playerBName }} ({{ match.playerBRank }})</td>
                  <td class="num">@if (match.status === 'Scheduled') { — } @else { {{ match.scoreA }}-{{ match.scoreB }} }</td>
                  <td class="num">@if (match.status === 'Completed' && !match.isDraw) { {{ signed(match.ratingDeltaA) }} / {{ signed(match.ratingDeltaB) }} } @else { — }</td>
                  <td>{{ matchStatusLabel[match.status] }}</td>
                </tr>
              } @empty { <tr><td colspan="5" class="muted">Chưa có trận.</td></tr> }
            </tbody>
          </table>
        </article>
      </section>
    }
  `,
})
export class PublicDetailComponent {
  private readonly api = inject(ApiService);
  private readonly route = inject(ActivatedRoute);
  readonly item = signal<PublicTournament | null>(null);
  readonly standings = signal<StandingRow[]>([]);
  readonly matches = signal<MatchItem[]>([]);
  readonly message = signal('');
  readonly disciplineLabel = disciplineLabel;
  readonly formatLabel = formatLabel;
  readonly matchStatusLabel = matchStatusLabel;
  readonly form = inject(FormBuilder).nonNullable.group({
    fullName: ['', Validators.required],
    phone: ['', Validators.required],
    clubName: [''],
    address: [''],
  });

  constructor() {
    const id = this.route.snapshot.paramMap.get('id')!;
    this.api.publicTournament(id).subscribe(value => this.item.set(value));
    this.api.publicStandings(id).subscribe(value => this.standings.set(value));
    this.api.publicMatches(id).subscribe(value => this.matches.set(value));
  }

  signed(value: number): string {
    return value > 0 ? `+${value}` : `${value}`;
  }

  submit(): void {
    const id = this.item()?.id;
    if (!id) return;
    this.api.publicRegister(id, this.form.getRawValue()).subscribe({
      next: row => this.message.set(row.status === 'Waitlisted' ? 'Giải đã đủ suất. Bạn được đưa vào danh sách chờ.' : 'Đăng ký đã gửi, chờ ban tổ chức xác nhận.'),
      error: err => this.message.set(errorText(err)),
    });
  }
}
