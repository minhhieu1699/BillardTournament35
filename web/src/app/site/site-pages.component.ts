import { DatePipe, DecimalPipe } from '@angular/common';
import { Component, computed, inject, signal } from '@angular/core';
import { FormBuilder, ReactiveFormsModule, Validators } from '@angular/forms';
import { ActivatedRoute, RouterLink } from '@angular/router';
import { ApiService } from '../core/api.service';
import {
  MatchItem, PublicClubCard, PublicClubDetail, PublicOverview, PublicPlayerDetail, PublicPlayerRating,
  PublicScheduleItem, PublicTournament, RankScoreRule, StandingRow, errorText,
} from '../core/models';
import { disciplineLabel, formatLabel, matchStatusLabel, rankLabel, relationLabel, signedPoints, statusLabel } from '../core/labels';
import { PlayerHistoryDialogComponent } from '../player-history-dialog.component';

function yearOf(value: string): number {
  return Number(value.slice(0, 4));
}

function viDate(value: string): string {
  const [year, month, day] = value.slice(0, 10).split('-');
  return `${Number(day)}/${Number(month)}/${year}`;
}

@Component({
  selector: 'app-site-home',
  imports: [RouterLink, DecimalPipe],
  template: `
    @if (data(); as overview) {
      <div class="home">
        <section class="home-hero">
          <div class="home-hero-copy">
            <p class="site-kicker">CUE Billiards</p>
            <h1>Giải bi-a {{ year() }}</h1>
            <p>Trung tâm theo dõi mùa giải, bảng xếp hạng, lịch thi đấu, câu lạc bộ, cơ thủ và các giải đang mở.</p>
            <div class="site-actions">
              <a class="site-btn" routerLink="/match-results">Lịch & kết quả</a>
              <a class="site-btn site-btn-soft" routerLink="/league-details">Bảng xếp hạng</a>
            </div>
          </div>
          <div class="home-year">
            <span>Năm đang xem</span>
            <div>
              <button type="button" (click)="shift(-1)" [disabled]="yearIndex() <= 0">‹</button>
              <strong>{{ year() }}</strong>
              <button type="button" (click)="shift(1)" [disabled]="yearIndex() >= years().length - 1">›</button>
            </div>
            <small>{{ years().length }} năm dữ liệu</small>
          </div>
        </section>
        <section class="home-stats">
          <article><span>Năm</span><strong>{{ year() }}</strong><small>Mùa đang chọn</small></article>
          <article><span>Câu lạc bộ</span><strong>{{ overview.clubCount }}</strong><small>CLB đã ghi nhận</small></article>
          <article><span>Cơ thủ</span><strong>{{ overview.playerCount }}</strong><small>Hồ sơ trong hệ thống</small></article>
          <article><span>Giải đấu</span><strong>{{ yearTournaments().length }}</strong><small>Giải trong năm</small></article>
        </section>
        @if (podiums().length) {
          <section>
            <p class="site-kicker">Vinh danh</p>
            <h2>Thành tích mùa {{ year() }}</h2>
            <div class="home-podium">
              @for (group of podiums(); track group.tournament.id) {
                <article class="home-podium-card">
                  <header><span class="home-series">{{ disciplineLabel[group.tournament.discipline] }}</span></header>
                  @for (row of group.rows; track row.playerId; let i = $index) {
                    <div class="home-place">
                      <span class="home-medal" [class.gold]="i === 0" [class.silver]="i === 1" [class.bronze]="i === 2"></span>
                      <div>
                        <span>{{ i === 0 ? 'Nhất' : i === 1 ? 'Nhì' : 'Ba' }}</span>
                        <a [routerLink]="['/players', row.playerId]">{{ row.playerName }}</a>
                      </div>
                    </div>
                  }
                </article>
              }
            </div>
          </section>
        }
        <section>
          <div class="home-head">
            <div>
              <p class="site-kicker">Cá nhân</p>
              <h2>Cơ thủ tiêu biểu {{ year() }}</h2>
            </div>
            <a routerLink="/players">Xem cơ thủ →</a>
          </div>
          <div class="home-featured">
            <article>
              <span>Thi đấu nhiều nhất</span>
              <h3>{{ mostPlayed()?.fullName || '—' }}</h3>
              <strong>{{ mostPlayed()?.matchesPlayed || 0 }} <small>trận</small></strong>
            </article>
            <article>
              <span>Thắng nhiều nhất</span>
              <h3>{{ mostWins()?.fullName || '—' }}</h3>
              <strong>{{ mostWins()?.wins || 0 }} <small>chiến thắng</small></strong>
            </article>
            <article>
              <span>Điểm cao nhất</span>
              <h3>{{ topRated()?.fullName || '—' }}</h3>
              <strong>{{ topRated()?.rating || 0 | number:'1.1-1' }} <small>điểm</small></strong>
            </article>
          </div>
        </section>
        <section>
          <div class="home-head">
            <div>
              <p class="site-kicker">Giải đấu</p>
              <h2>Đăng ký và lịch</h2>
            </div>
            <a routerLink="/tournaments">Xem tất cả →</a>
          </div>
          <div class="home-events">
            @for (item of yearTournaments(); track item.id) {
              <article class="home-event">
                <span class="site-pill">{{ disciplineLabel[item.discipline] }}</span>
                <h3>{{ item.name }}</h3>
                <dl>
                  <div><span>Thể thức</span><strong>{{ formatLabel[item.format] }}</strong></div>
                  <div><span>Thời gian</span><strong>{{ viDate(item.startDate) }}</strong></div>
                  <div><span>Địa điểm</span><strong>{{ item.venue }}</strong></div>
                </dl>
                <div class="home-fill">
                  <div><span>Đã đăng ký</span><strong>{{ item.occupied }} / {{ item.maxPlayers }}</strong></div>
                  <i><b [style.width.%]="fill(item)"></b></i>
                </div>
                <a class="home-event-btn" [routerLink]="['/tournaments', item.id]">Lịch thi đấu</a>
              </article>
            } @empty { <p class="site-muted">Chưa có giải công khai trong năm này.</p> }
          </div>
        </section>
        <section>
          <div class="home-head">
            <div>
              <p class="site-kicker">Điều lệ</p>
              <h2>Cập nhật mới nhất</h2>
            </div>
            <a routerLink="/news">Xem điều lệ →</a>
          </div>
          <div class="home-news">
            @for (item of homeNews(); track item.id) {
              <a [routerLink]="['/news', item.id]">
                <strong>{{ item.title }}</strong>
                <span>{{ viDate(item.date) }}</span>
              </a>
            } @empty { <p class="site-muted">Chưa có điều lệ công khai.</p> }
          </div>
        </section>
      </div>
    } @else {
      <p class="site-muted">Đang tải dữ liệu mùa giải…</p>
    }
  `,
})
export class SiteHomeComponent {
  private readonly api = inject(ApiService);
  readonly data = signal<PublicOverview | null>(null);
  readonly year = signal(new Date().getFullYear());
  readonly podiums = signal<{ tournament: PublicTournament; rows: StandingRow[] }[]>([]);
  readonly disciplineLabel = disciplineLabel;
  readonly formatLabel = formatLabel;
  readonly viDate = viDate;
  readonly years = computed(() => {
    const values = [...new Set((this.data()?.tournaments ?? []).map(item => yearOf(item.startDate)))].sort((a, b) => a - b);
    return values.length ? values : [this.year()];
  });
  readonly yearIndex = computed(() => Math.max(0, this.years().indexOf(this.year())));
  readonly yearTournaments = computed(() => (this.data()?.tournaments ?? []).filter(item => yearOf(item.startDate) === this.year()));
  readonly mostPlayed = computed(() => [...this.ratings()].sort((a, b) => b.matchesPlayed - a.matchesPlayed || b.rating - a.rating)[0]);
  readonly mostWins = computed(() => [...this.ratings()].sort((a, b) => b.wins - a.wins || b.rating - a.rating)[0]);
  readonly topRated = computed(() => this.ratings()[0]);
  readonly homeNews = computed(() => {
    const news = this.data()?.news ?? [];
    if (news.length) return news.slice(0, 3);
    return this.yearTournaments().slice(0, 3).map(item => ({ id: item.id, title: item.name, date: item.startDate, venue: item.venue }));
  });
  private readonly ratings = signal<PublicPlayerRating[]>([]);

  constructor() {
    this.api.publicOverview().subscribe(value => {
      this.data.set(value);
      const years = [...new Set(value.tournaments.map(item => yearOf(item.startDate)))].sort((a, b) => a - b);
      if (years.length) this.year.set(years[years.length - 1]);
      this.loadPodium();
    });
    this.api.publicRatings().subscribe(value => this.ratings.set(value));
  }

  shift(step: number): void {
    const next = this.years()[this.yearIndex() + step];
    if (!next) return;
    this.year.set(next);
    this.loadPodium();
  }

  fill(item: PublicTournament): number {
    return item.maxPlayers ? Math.min(100, Math.round(item.occupied / item.maxPlayers * 100)) : 0;
  }

  private loadPodium(): void {
    const tournaments = this.yearTournaments();
    if (!tournaments.length) {
      this.podiums.set([]);
      return;
    }
    const groups: { tournament: PublicTournament; rows: StandingRow[] }[] = [];
    let left = tournaments.length;
    for (const tournament of tournaments) {
      this.api.publicStandings(tournament.id).subscribe(rows => {
        groups.push({ tournament, rows: rows.slice(0, 3) });
        left -= 1;
        if (left === 0) {
          this.podiums.set(tournaments
            .map(item => groups.find(group => group.tournament.id === item.id))
            .filter((group): group is { tournament: PublicTournament; rows: StandingRow[] } => !!group && group.rows.length > 0));
        }
      });
    }
  }
}

@Component({
  selector: 'app-site-standings',
  imports: [RouterLink, DecimalPipe],
  template: `
    <p class="site-kicker">Bảng xếp hạng</p>
    <h1>Bảng Xếp Hạng</h1>
    <p class="site-muted">Thứ tự cơ thủ theo giải, trận đã đấu và điểm bảng.</p>
    <div class="site-toolbar">
      <select [value]="tournamentId()" (change)="pick($event)">
        @for (item of tournaments(); track item.id) { <option [value]="item.id">{{ item.name }}</option> }
      </select>
    </div>
    <div class="site-split">
      <section class="site-card">
        <div class="site-head"><h2>{{ current()?.name || 'Giải' }}</h2><span>{{ rows().length }} cơ thủ</span></div>
        <table class="site-table">
          <thead><tr><th class="num">Hạng</th><th>Cơ thủ</th><th class="num">Trận</th><th class="num">Thắng</th><th class="num">Thua</th><th class="num">Điểm bảng</th></tr></thead>
          <tbody>
            @for (row of rows(); track row.playerId) {
              <tr>
                <td class="num"><span class="site-place" [class.top]="row.place <= 3">{{ row.place }}</span></td>
                <td><a [routerLink]="['/players', row.playerId]">{{ row.playerName }}</a></td>
                <td class="num">{{ row.played }}</td>
                <td class="num">{{ row.wins }}</td>
                <td class="num">{{ row.losses }}</td>
                <td class="num site-points">{{ row.tablePoints | number:'1.0-1' }}</td>
              </tr>
            } @empty { <tr><td colspan="6" class="site-muted">Chưa có bảng xếp hạng.</td></tr> }
          </tbody>
        </table>
      </section>
      <aside class="site-card">
        <p class="site-kicker">Thống kê</p>
        <h2>{{ current()?.name || 'Giải' }}</h2>
        <div class="site-mini">
          <article><b>{{ rows().length }}</b><span>Cơ thủ</span></article>
          <article><b>{{ played() }}</b><span>Lượt trận</span></article>
          <article><b>{{ average() | number:'1.1-1' }}</b><span>Điểm TB</span></article>
          <article><b>{{ gap() | number:'1.1-1' }}</b><span>Cách biệt đầu-cuối</span></article>
        </div>
        @if (rows()[0]; as lead) {
          <p>Dẫn đầu: <a [routerLink]="['/players', lead.playerId]">{{ lead.playerName }}</a> · {{ lead.tablePoints }} điểm</p>
        }
      </aside>
    </div>
  `,
})
export class SiteStandingsComponent {
  private readonly api = inject(ApiService);
  readonly tournaments = signal<PublicTournament[]>([]);
  readonly tournamentId = signal('');
  readonly rows = signal<StandingRow[]>([]);
  readonly current = computed(() => this.tournaments().find(item => item.id === this.tournamentId()) ?? null);
  readonly played = computed(() => this.rows().reduce((sum, row) => sum + row.played, 0) / 2);
  readonly average = computed(() => this.rows().length ? this.rows().reduce((sum, row) => sum + row.tablePoints, 0) / this.rows().length : 0);
  readonly gap = computed(() => this.rows().length ? this.rows()[0].tablePoints - this.rows()[this.rows().length - 1].tablePoints : 0);

  constructor() {
    this.api.publicTournaments().subscribe(items => {
      this.tournaments.set(items);
      if (items[0]) this.load(items[0].id);
    });
  }

  pick(event: Event): void {
    this.load((event.target as HTMLSelectElement).value);
  }

  private load(id: string): void {
    this.tournamentId.set(id);
    this.api.publicStandings(id).subscribe(rows => this.rows.set(rows));
  }
}

@Component({
  selector: 'app-site-schedule',
  imports: [RouterLink, DatePipe],
  template: `
    <p class="site-kicker">Lịch thi đấu</p>
    <h1>Lịch Thi Đấu & Kết Quả</h1>
    <p class="site-muted">Các trận theo giải và vòng đấu.</p>
    <div class="site-stats">
      <article><span>Tổng trận</span><b>{{ filtered().length }}</b></article>
      <article><span>Đã xong</span><b>{{ done() }}</b></article>
      <article><span>Sắp tới</span><b>{{ filtered().length - done() }}</b></article>
      <article><span>Giải</span><b>{{ tournaments().length }}</b></article>
    </div>
    <div class="site-pills">
      <button type="button" [class.active]="!tournamentId()" (click)="tournamentId.set('')">Tất cả giải</button>
      @for (item of tournaments(); track item.id) {
        <button type="button" [class.active]="tournamentId() === item.id" (click)="tournamentId.set(item.id)">{{ item.name }}</button>
      }
    </div>
    @for (group of groups(); track group.round) {
      <section>
        <h2>Vòng {{ group.round }} <small>{{ group.items.length }} trận</small></h2>
        <div class="site-grid-2">
          @for (match of group.items; track match.id) {
            <article class="site-card site-match">
              <p class="site-muted">{{ match.playedAt ? (match.playedAt | date:'dd/MM/yyyy') : 'Chưa xếp giờ' }} · {{ match.tournamentName }} · {{ matchStatusLabel[match.status] }}@if (match.tableName) { · {{ match.tableName }} }</p>
              <div>
                <b>{{ match.playerAName }} <small>({{ match.playerARank }})</small></b>
                <strong>@if (match.status === 'Scheduled') { VS } @else { {{ match.scoreA }} - {{ match.scoreB }} }</strong>
                <b>{{ match.playerBName }} <small>({{ match.playerBRank }})</small></b>
              </div>
              @if (match.status !== 'Scheduled') {
                <p class="site-muted">Điểm {{ match.ratingDeltaA > 0 ? '+' : '' }}{{ match.ratingDeltaA }} / {{ match.ratingDeltaB > 0 ? '+' : '' }}{{ match.ratingDeltaB }}</p>
              }
              <a [routerLink]="['/tournaments', match.tournamentId]">Xem giải</a>
            </article>
          }
        </div>
      </section>
    } @empty { <p class="site-muted">Chưa có trận trong lựa chọn này.</p> }
  `,
})
export class SiteScheduleComponent {
  private readonly api = inject(ApiService);
  readonly matches = signal<PublicScheduleItem[]>([]);
  readonly tournaments = signal<PublicTournament[]>([]);
  readonly tournamentId = signal('');
  readonly matchStatusLabel = matchStatusLabel;
  readonly filtered = computed(() => this.matches().filter(item => !this.tournamentId() || item.tournamentId === this.tournamentId()));
  readonly done = computed(() => this.filtered().filter(item => item.status !== 'Scheduled').length);
  readonly groups = computed(() => {
    const map = new Map<number, PublicScheduleItem[]>();
    for (const item of this.filtered()) {
      const list = map.get(item.roundNumber) ?? [];
      list.push(item);
      map.set(item.roundNumber, list);
    }
    return [...map.entries()].sort((a, b) => a[0] - b[0]).map(([round, items]) => ({ round, items }));
  });

  constructor() {
    this.api.publicSchedule().subscribe(value => this.matches.set(value));
    this.api.publicTournaments().subscribe(value => this.tournaments.set(value));
  }
}

@Component({
  selector: 'app-site-players',
  imports: [RouterLink, DecimalPipe, PlayerHistoryDialogComponent],
  template: `
    <h1>Danh Sách Cơ Thủ</h1>
    <div class="site-toolbar">
      <input [value]="query()" (input)="query.set(($any($event.target)).value)" placeholder="Tìm theo tên cơ thủ...">
      <select [value]="sort()" (change)="sort.set(($any($event.target)).value)">
        <option value="rating">Sắp xếp: Điểm cao nhất</option>
        <option value="name">Sắp xếp: Tên A-Z</option>
      </select>
    </div>
    <div class="site-pills">
      <button type="button" [class.active]="!rank()" (click)="rank.set('')">Tất cả hạng</button>
      @for (item of ranks; track item) {
        <button type="button" [class.active]="rank() === item" (click)="rank.set(item)">Hạng {{ item }}</button>
      }
    </div>
    <p class="site-muted">Tìm thấy {{ filtered().length }} cơ thủ</p>
    <table class="site-table">
      <thead><tr><th class="num">#</th><th>Cơ thủ</th><th>CLB</th><th>Hạng</th><th class="num">Điểm</th><th class="num">Trận</th><th class="num">Tỉ lệ thắng</th></tr></thead>
      <tbody>
        @for (player of filtered(); track player.id; let i = $index) {
          <tr>
            <td class="num">{{ i + 1 }}</td>
            <td>
              <a [routerLink]="['/players', player.id]">{{ player.fullName }}</a>
              <button class="site-btn" type="button" (click)="openHistory(player)">Lịch sử</button>
            </td>
            <td>{{ player.clubName || 'Chưa có CLB' }}</td>
            <td><span class="site-rank">{{ player.scoreRank }}</span></td>
            <td class="num">{{ player.rating | number:'1.1-1' }}</td>
            <td class="num">{{ player.matchesPlayed }}</td>
            <td class="num">{{ player.matchesPlayed ? ((player.wins / player.matchesPlayed) * 100 | number:'1.0-0') + '%' : '—' }}</td>
          </tr>
        } @empty { <tr><td colspan="7" class="site-muted">Chưa có cơ thủ.</td></tr> }
      </tbody>
    </table>
    @if (historyPlayer(); as item) {
      <app-player-history-dialog [playerName]="item.fullName" [history]="item.history" (closed)="historyPlayer.set(null)" />
    }
  `,
})
export class SitePlayersComponent {
  private readonly api = inject(ApiService);
  readonly players = signal<PublicPlayerRating[]>([]);
  readonly historyPlayer = signal<PublicPlayerDetail | null>(null);
  readonly query = signal('');
  readonly rank = signal('');
  readonly sort = signal('rating');
  readonly ranks = ['A', 'B', 'C', 'D', 'E', 'F', 'G', 'H'];
  readonly filtered = computed(() => {
    const q = this.query().trim().toLowerCase();
    const rows = this.players().filter(item => (!q || item.fullName.toLowerCase().includes(q)) && (!this.rank() || item.scoreRank === this.rank()));
    return this.sort() === 'name' ? [...rows].sort((a, b) => a.fullName.localeCompare(b.fullName, 'vi')) : [...rows].sort((a, b) => b.rating - a.rating);
  });

  constructor() {
    this.api.publicRatings().subscribe(value => this.players.set(value));
  }

  openHistory(player: PublicPlayerRating): void {
    this.api.publicPlayer(player.id).subscribe(value => this.historyPlayer.set(value));
  }
}

@Component({
  selector: 'app-site-player',
  imports: [RouterLink, DecimalPipe, PlayerHistoryDialogComponent],
  template: `
    @if (player(); as item) {
      <p class="site-kicker">Hồ sơ cơ thủ</p>
      <h1>{{ item.fullName }}</h1>
      <p class="site-muted">{{ item.code }} · {{ rankLabel[item.rankLevel] || item.rankLevel }} · hạng {{ item.scoreRank }}</p>
      <div class="site-stats">
        <article><span>Điểm</span><b>{{ item.rating | number:'1.1-1' }}</b></article>
        <article><span>Trận</span><b>{{ item.matchesPlayed }}</b></article>
        <article><span>Thắng</span><b>{{ item.wins }}</b></article>
        <article><span>Tỉ lệ thắng</span><b>{{ item.matchesPlayed ? ((item.wins / item.matchesPlayed) * 100 | number:'1.0-0') : 0 }}%</b></article>
      </div>
      @if (item.clubId) { <p>CLB: <a [routerLink]="['/teams', item.clubId]">{{ item.clubName }}</a></p> }
      <button class="site-btn" type="button" (click)="historyOpen.set(true)">Xem lịch sử</button>
      @if (historyOpen()) {
        <app-player-history-dialog [playerName]="item.fullName" [history]="item.history" (closed)="historyOpen.set(false)" />
      }
    }
  `,
})
export class SitePlayerComponent {
  readonly player = signal<PublicPlayerDetail | null>(null);
  readonly historyOpen = signal(false);
  readonly rankLabel = rankLabel;
  constructor() {
    const id = inject(ActivatedRoute).snapshot.paramMap.get('id')!;
    inject(ApiService).publicPlayer(id).subscribe(value => this.player.set(value));
  }
}

@Component({
  selector: 'app-site-teams',
  imports: [RouterLink, DecimalPipe],
  template: `
    <h1>Danh Sách CLB</h1>
    <div class="site-toolbar">
      <input [value]="query()" (input)="query.set(($any($event.target)).value)" placeholder="Tìm theo tên CLB, thành phố...">
    </div>
    <p class="site-muted">Tìm thấy {{ filtered().length }} CLB</p>
    <div class="site-grid-3">
      @for (club of filtered(); track club.id) {
        <a class="site-card site-club" [routerLink]="['/teams', club.id]">
          <span class="site-avatar">{{ initials(club.name) }}</span>
          <div>
            <b>{{ club.name }}</b>
            <small>{{ club.city || 'Chưa ghi thành phố' }} · {{ club.playerCount }} cơ thủ · {{ club.averageRating | number:'1.0-1' }} điểm TB</small>
          </div>
        </a>
      } @empty { <p class="site-muted">Chưa có câu lạc bộ.</p> }
    </div>
  `,
})
export class SiteTeamsComponent {
  private readonly api = inject(ApiService);
  readonly clubs = signal<PublicClubCard[]>([]);
  readonly query = signal('');
  readonly filtered = computed(() => {
    const q = this.query().trim().toLowerCase();
    return this.clubs().filter(item => !q || item.name.toLowerCase().includes(q) || (item.city ?? '').toLowerCase().includes(q));
  });
  constructor() { this.api.publicClubs().subscribe(value => this.clubs.set(value)); }
  initials(name: string): string {
    return name.split(/\s+/).filter(Boolean).slice(0, 2).map(part => part[0]).join('').toUpperCase();
  }
}

@Component({
  selector: 'app-site-team',
  imports: [RouterLink, DecimalPipe],
  template: `
    @if (club(); as item) {
      <p class="site-kicker">Hồ sơ câu lạc bộ</p>
      <h1>{{ item.name }}</h1>
      <p class="site-muted">{{ item.city || 'Chưa ghi thành phố' }}</p>
      <div class="site-stats">
        <article><span>Cơ thủ</span><b>{{ item.playerCount }}</b></article>
        <article><span>Điểm TB</span><b>{{ item.averageRating | number:'1.1-1' }}</b></article>
      </div>
      <div class="site-grid-3">
        @for (player of item.players; track player.id) {
          <a class="site-card" [routerLink]="['/players', player.id]">
            <b>{{ player.fullName }}</b>
            <small>Hạng {{ player.scoreRank }} · {{ player.rating | number:'1.1-1' }} điểm</small>
          </a>
        } @empty { <p class="site-muted">CLB chưa có cơ thủ.</p> }
      </div>
    }
  `,
})
export class SiteTeamComponent {
  readonly club = signal<PublicClubDetail | null>(null);
  constructor() {
    const id = inject(ActivatedRoute).snapshot.paramMap.get('id')!;
    inject(ApiService).publicClub(id).subscribe(value => this.club.set(value));
  }
}

@Component({
  selector: 'app-site-tournaments',
  imports: [RouterLink],
  template: `
    <p class="site-kicker">Giải đấu</p>
    <h1>Giải Đấu Cá Nhân</h1>
    <p class="site-muted">Giải công khai, tình trạng đăng ký và lịch thi đấu. Điểm bảng xếp hạng trong giải. Điểm cá nhân cộng trừ theo hạng lúc thi đấu: cùng hạng, hơn hạng hoặc kém hạng.</p>
    <div class="site-stats">
      <article><span>Tổng giải</span><b>{{ items().length }}</b></article>
      <article><span>Đang mở đăng ký</span><b>{{ open() }}</b></article>
      <article><span>Suất đã nhận</span><b>{{ occupied() }}</b></article>
    </div>
    <div class="site-grid-4">
      @for (item of items(); track item.id) {
        <article class="site-card site-event">
          <span class="site-pill">{{ disciplineLabel[item.discipline] }}</span>
          <h3>{{ item.name }}</h3>
          <p>{{ formatLabel[item.format] }} · {{ statusLabel[item.status] }}</p>
          <p>Thời gian <b>{{ item.startDate }}</b></p>
          <p>Địa điểm <b>{{ item.venue }}</b></p>
          <p>Đã đăng ký <b>{{ item.occupied }} / {{ item.maxPlayers }}</b></p>
          <a class="site-btn" [routerLink]="['/tournaments', item.id]">Lịch thi đấu</a>
        </article>
      } @empty { <p class="site-muted">Chưa có giải công khai.</p> }
    </div>
  `,
})
export class SiteTournamentsComponent {
  private readonly api = inject(ApiService);
  readonly items = signal<PublicTournament[]>([]);
  readonly disciplineLabel = disciplineLabel;
  readonly formatLabel = formatLabel;
  readonly statusLabel = statusLabel;
  readonly open = computed(() => this.items().filter(item => item.status === 'RegistrationOpen').length);
  readonly occupied = computed(() => this.items().reduce((sum, item) => sum + item.occupied, 0));
  constructor() { this.api.publicTournaments().subscribe(value => this.items.set(value)); }
}

@Component({
  selector: 'app-site-tournament',
  imports: [ReactiveFormsModule, RouterLink, DecimalPipe],
  template: `
    @if (item(); as tournament) {
      <a routerLink="/tournaments">Tất cả giải</a>
      <h1>{{ tournament.name }}</h1>
      <p>{{ tournament.organizer }} · {{ tournament.venue }} · {{ tournament.startDate }} → {{ tournament.endDate }}</p>
      <p class="site-muted">{{ disciplineLabel[tournament.discipline] }} · {{ formatLabel[tournament.format] }} · {{ tournament.occupied }}/{{ tournament.maxPlayers }} suất</p>
      @if (tournament.lawText) { <p>{{ tournament.lawText }}</p> }
      <section class="site-card">
        <h2>Danh mục tính điểm cá nhân</h2>
        <p class="site-muted">Điểm bảng dùng để xếp hạng trong giải. Điểm cá nhân cộng hoặc trừ theo hạng của hai cơ thủ lúc vào trận.</p>
        <table class="site-table">
          <thead><tr><th>Quan hệ lúc thi đấu</th><th class="num">Hạng lệch từ</th><th class="num">Người thắng</th><th class="num">Người thua</th></tr></thead>
          <tbody>
            @for (rule of rules(); track rule.id) {
              <tr>
                <td>{{ relationLabel[rule.relation] || rule.relation }}</td>
                <td class="num">{{ rule.rankGap }}</td>
                <td class="num">{{ signedPoints(rule.winnerPoints) }}</td>
                <td class="num">{{ signedPoints(rule.loserPoints) }}</td>
              </tr>
            } @empty { <tr><td colspan="4" class="site-muted">Chưa có danh mục tính điểm.</td></tr> }
          </tbody>
        </table>
      </section>
      @if (tournament.status === 'RegistrationOpen') {
        <form class="site-card site-form" [formGroup]="form" (ngSubmit)="submit()">
          <h2>Đăng ký tham gia</h2>
          <input formControlName="fullName" placeholder="Họ tên">
          <input formControlName="phone" placeholder="Số điện thoại">
          <input formControlName="clubName" placeholder="Câu lạc bộ">
          <input formControlName="address" placeholder="Địa chỉ">
          <button class="site-btn" type="submit" [disabled]="form.invalid">Gửi đăng ký</button>
          @if (message()) { <p>{{ message() }}</p> }
        </form>
      }
      <section class="site-card">
        <h2>Bảng xếp hạng</h2>
        <table class="site-table">
          <thead><tr><th class="num">#</th><th>Cơ thủ</th><th>Hạng hiện tại</th><th class="num">Điểm cá nhân</th><th class="num">Cộng trừ giải này</th><th class="num">Trận</th><th class="num">T-H-B</th><th class="num">Điểm bảng</th></tr></thead>
          <tbody>
            @for (row of standings(); track row.playerId) {
              <tr>
                <td class="num">{{ row.place }}</td>
                <td><a [routerLink]="['/players', row.playerId]">{{ row.playerName }}</a></td>
                <td>{{ row.scoreRank }}</td>
                <td class="num">{{ row.rating | number:'1.1-1' }}</td>
                <td class="num">{{ signedPoints(row.ratingDelta) }}</td>
                <td class="num">{{ row.played }}</td>
                <td class="num">{{ row.wins }}-{{ row.draws }}-{{ row.losses }}</td>
                <td class="num">{{ row.tablePoints }}</td>
              </tr>
            } @empty { <tr><td colspan="8" class="site-muted">Chưa có bảng xếp hạng.</td></tr> }
          </tbody>
        </table>
      </section>
      <section class="site-card">
        <h2>Kết quả trận</h2>
        <p class="site-muted">Hạng trong ngoặc là hạng lúc vào trận.</p>
        @for (match of matches(); track match.id) {
          <p>{{ match.playerAName }} ({{ match.playerARank }})
            @if (match.status === 'Scheduled') { VS } @else { {{ match.scoreA }}-{{ match.scoreB }} }
            {{ match.playerBName }} ({{ match.playerBRank }}) · {{ matchStatusLabel[match.status] }}
            @if (match.tableName) { · {{ match.tableName }} }
            @if (match.rankRelation) { · {{ relationLabel[match.rankRelation] }} · lệch {{ match.rankGap }} }
            @if (match.status !== 'Scheduled') { · {{ signedPoints(match.ratingDeltaA) }}/{{ signedPoints(match.ratingDeltaB) }} }</p>
        } @empty { <p class="site-muted">Chưa có trận.</p> }
      </section>
      <section class="site-card">
        <h2>Lịch sử thi đấu</h2>
        <p class="site-muted">Cộng trừ là điểm cá nhân của từng cơ thủ sau trận đó.</p>
        <table class="site-table">
          <thead><tr><th>Cơ thủ</th><th>Đối thủ</th><th>Hạng lúc đấu</th><th class="num">Tỷ số</th><th>Quan hệ</th><th class="num">Cộng trừ</th><th class="num">Điểm sau</th></tr></thead>
          <tbody>
            @for (row of history(); track row.key) {
              <tr>
                <td><a [routerLink]="['/players', row.playerId]">{{ row.playerName }}</a></td>
                <td>{{ row.opponentName }}</td>
                <td>{{ row.playerRank }} gặp {{ row.opponentRank }}</td>
                <td class="num">{{ row.scoreFor }}-{{ row.scoreAgainst }}</td>
                <td>{{ row.relation }}</td>
                <td class="num">{{ signedPoints(row.delta) }}</td>
                <td class="num">{{ row.ratingAfter | number:'1.1-1' }}</td>
              </tr>
            } @empty { <tr><td colspan="7" class="site-muted">Chưa có trận được tính điểm.</td></tr> }
          </tbody>
        </table>
      </section>
    }
  `,
})
export class SiteTournamentComponent {
  private readonly api = inject(ApiService);
  readonly item = signal<PublicTournament | null>(null);
  readonly standings = signal<StandingRow[]>([]);
  readonly matches = signal<MatchItem[]>([]);
  readonly rules = signal<RankScoreRule[]>([]);
  readonly message = signal('');
  readonly disciplineLabel = disciplineLabel;
  readonly formatLabel = formatLabel;
  readonly matchStatusLabel = matchStatusLabel;
  readonly relationLabel = relationLabel;
  readonly signedPoints = signedPoints;
  readonly history = computed(() => this.matches()
    .filter(match => match.status === 'Completed' && !match.isDraw)
    .flatMap(match => [this.historyRow(match, true), this.historyRow(match, false)]));
  readonly form = inject(FormBuilder).nonNullable.group({
    fullName: ['', Validators.required],
    phone: ['', Validators.required],
    clubName: [''],
    address: [''],
  });

  constructor() {
    const id = inject(ActivatedRoute).snapshot.paramMap.get('id')!;
    this.api.publicTournament(id).subscribe(value => this.item.set(value));
    this.api.publicStandings(id).subscribe(value => this.standings.set(value));
    this.api.publicMatches(id).subscribe(value => this.matches.set(value));
    this.api.publicScoreRules().subscribe(value => this.rules.set(value));
  }

  private historyRow(match: MatchItem, playerA: boolean) {
    const delta = playerA ? match.ratingDeltaA : match.ratingDeltaB;
    const before = playerA ? match.playerARating : match.playerBRating;
    return {
      key: `${match.id}-${playerA ? 'a' : 'b'}`,
      playerId: playerA ? match.playerAId : match.playerBId,
      playerName: playerA ? match.playerAName : match.playerBName,
      opponentName: playerA ? match.playerBName : match.playerAName,
      playerRank: playerA ? match.playerARank : match.playerBRank,
      opponentRank: playerA ? match.playerBRank : match.playerARank,
      scoreFor: playerA ? match.scoreA : match.scoreB,
      scoreAgainst: playerA ? match.scoreB : match.scoreA,
      relation: match.rankRelation ? `${relationLabel[match.rankRelation] || match.rankRelation} · lệch ${match.rankGap}` : '—',
      delta,
      ratingAfter: Math.round((before + delta) * 10) / 10,
    };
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

@Component({
  selector: 'app-site-news',
  imports: [RouterLink],
  template: `
    <h1>Điều lệ</h1>
    <div class="site-news">
      @for (item of items(); track item.id) {
        <a [routerLink]="['/news', item.id]"><b>{{ item.title }}</b><span>{{ item.date }}</span></a>
      } @empty { <p class="site-muted">Chưa có điều lệ công khai.</p> }
    </div>
  `,
})
export class SiteNewsComponent {
  readonly items = signal<PublicOverview['news']>([]);
  constructor() { inject(ApiService).publicOverview().subscribe(value => this.items.set(value.news)); }
}

@Component({
  selector: 'app-site-news-detail',
  imports: [RouterLink],
  template: `
    @if (item(); as news) {
      <a routerLink="/news">Tất cả điều lệ</a>
      <h1>{{ news.name }}</h1>
      <p class="site-muted">{{ news.startDate }} · {{ news.venue }}</p>
      <article class="site-card"><p>{{ news.lawText || 'Giải chưa công bố điều lệ.' }}</p></article>
    }
  `,
})
export class SiteNewsDetailComponent {
  readonly item = signal<PublicTournament | null>(null);
  constructor() {
    const id = inject(ActivatedRoute).snapshot.paramMap.get('id')!;
    inject(ApiService).publicTournament(id).subscribe(value => this.item.set(value));
  }
}
