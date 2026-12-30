import { Component, inject, signal } from '@angular/core';
import { RouterLink } from '@angular/router';
import { ApiService } from '../core/api.service';
import { Dashboard } from '../core/models';
import { disciplineLabel, statusLabel, chipClass } from '../core/labels';

@Component({
  selector: 'app-dashboard',
  imports: [RouterLink],
  template: `
    <section class="page">
      <div class="page-head">
        <div>
          <h1>Tổng quan</h1>
          <p class="muted">Số liệu lấy từ giải đấu, cơ thủ và đăng ký đang có trong hệ thống.</p>
        </div>
      </div>
      @if (data(); as dash) {
        <div class="grid-stats">
          <article class="stat"><b>{{ dash.tournamentTotal }}</b><span>Giải đấu</span></article>
          <article class="stat"><b>{{ dash.registrationOpen }}</b><span>Đang mở đăng ký</span></article>
          <article class="stat"><b>{{ dash.upcoming }}</b><span>Sắp thi đấu</span></article>
          <article class="stat"><b>{{ dash.inProgress }}</b><span>Đang diễn ra</span></article>
          <article class="stat"><b>{{ dash.completed }}</b><span>Đã hoàn thành</span></article>
          <article class="stat"><b>{{ dash.playerTotal }}</b><span>Cơ thủ</span></article>
          <article class="stat"><b>{{ dash.registrationConfirmed }}</b><span>Suất đã nhận</span></article>
          <article class="stat"><b>{{ dash.registrationPending }}</b><span>Chờ xác nhận</span></article>
          <article class="stat"><b>{{ dash.registrationWaitlisted }}</b><span>Danh sách chờ</span></article>
        </div>
        <div class="cards">
          @for (item of dash.activeTournaments; track item.id) {
            <a class="event" [routerLink]="['/manage/tournaments', item.id]">
              <span [class]="chip(item.status)">{{ statusLabel[item.status] }}</span>
              <h2>{{ item.name }}</h2>
              <p class="muted">{{ item.venue }} · {{ disciplineLabel[item.discipline] }} · {{ item.occupied }}/{{ item.maxPlayers }} suất</p>
            </a>
          } @empty {
            <p class="muted">Chưa có giải đang mở đăng ký hoặc đang thi đấu.</p>
          }
        </div>
      }
    </section>
  `,
})
export class DashboardComponent {
  private readonly api = inject(ApiService);
  readonly data = signal<Dashboard | null>(null);
  readonly statusLabel = statusLabel;
  readonly disciplineLabel = disciplineLabel;
  readonly chip = chipClass;

  constructor() {
    this.api.dashboard().subscribe(value => this.data.set(value));
  }
}
