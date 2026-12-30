import { DatePipe } from '@angular/common';
import { Component, computed, inject, signal } from '@angular/core';
import { FormBuilder, ReactiveFormsModule, Validators } from '@angular/forms';
import { ActivatedRoute, RouterLink } from '@angular/router';
import { MatButtonModule } from '@angular/material/button';
import { MatCheckboxModule } from '@angular/material/checkbox';
import { MatFormFieldModule } from '@angular/material/form-field';
import { MatInputModule } from '@angular/material/input';
import { MatSelectModule } from '@angular/material/select';
import { MatSnackBar, MatSnackBarModule } from '@angular/material/snack-bar';
import { ApiService } from '../core/api.service';
import { AuthService } from '../core/auth.service';
import { AuditItem, MatchItem, Player, RankScoreRule, Registration, StandingRow, Tournament, errorText } from '../core/models';
import { chipClass, criteriaLabel, disciplineLabel, formatLabel, matchStatusLabel, rankLabel, relationLabel, signedPoints, statusLabel, winLabel } from '../core/labels';
import { FormDialogComponent } from '../form-dialog.component';

@Component({
  selector: 'app-tournament-detail',
  imports: [DatePipe, ReactiveFormsModule, RouterLink, MatButtonModule, MatFormFieldModule, MatInputModule, MatSelectModule, MatCheckboxModule, MatSnackBarModule, FormDialogComponent],
  template: `
    @if (item(); as tournament) {
      <section class="page">
        <div class="page-head">
          <div>
            <span [class]="chip(tournament.status)">{{ statusLabel[tournament.status] }}</span>
            <h1>{{ tournament.name }}</h1>
            <p class="muted">{{ tournament.code }} · {{ tournament.organizer }} · {{ tournament.venue }}</p>
          </div>
          <div class="actions">
            <a mat-button routerLink="/manage/tournaments">Danh sách</a>
            @if (auth.canWrite() && tournament.status !== 'Cancelled') {
              <a mat-stroked-button [routerLink]="['/manage/tournaments', tournament.id, 'edit']">Sửa</a>
            }
          </div>
        </div>
        <div class="grid-stats">
          <article class="stat"><b>{{ tournament.occupied }}/{{ tournament.maxPlayers }}</b><span>Suất đã nhận</span></article>
          <article class="stat"><b>{{ tournament.pending }}</b><span>Chờ xác nhận</span></article>
          <article class="stat"><b>{{ tournament.waitlisted }}</b><span>Danh sách chờ</span></article>
          <article class="stat"><b>{{ tournament.startDate }}</b><span>Khai mạc</span></article>
        </div>
        <article class="panel">
          <p>{{ disciplineLabel[tournament.discipline] }} · {{ formatLabel[tournament.format] }} · {{ winLabel[tournament.rules.winCondition] }} {{ tournament.rules.targetValue }}</p>
          <p>Điểm bảng thắng/hòa/thua: {{ tournament.rules.winPoints }}/{{ tournament.rules.drawPoints }}/{{ tournament.rules.lossPoints }}. Hòa: {{ tournament.rules.allowDraw ? 'có' : 'không' }}.</p>
          <p>Xếp hạng giải: {{ criteriaText(tournament) }}</p>
          <p class="muted">{{ tournament.lawText || 'Chưa nhập luật chữ.' }} Hạn đăng ký {{ tournament.registrationDeadline }}.</p>
          <p class="muted">Điểm cá nhân lấy theo danh mục hạng bên dưới, tính theo hạng của hai cơ thủ lúc vào trận. Điểm bảng chỉ dùng để xếp hạng trong giải. Trận hòa và trận bỏ cuộc không đổi điểm cá nhân.</p>
          <table>
            <thead><tr><th>Quan hệ lúc thi đấu</th><th class="num">Hạng lệch từ</th><th class="num">Người thắng</th><th class="num">Người thua</th></tr></thead>
            <tbody>
              @for (rule of rules(); track rule.id) {
                <tr>
                  <td>{{ relationLabel[rule.relation] || rule.relation }}</td>
                  <td class="num">{{ rule.rankGap }}</td>
                  <td class="num">{{ signed(rule.winnerPoints) }}</td>
                  <td class="num">{{ signed(rule.loserPoints) }}</td>
                </tr>
              } @empty { <tr><td colspan="4" class="muted">Chưa có danh mục tính điểm.</td></tr> }
            </tbody>
          </table>
        </article>
        @if (auth.canWrite()) {
          <div class="actions">
            @for (action of transitions(tournament.status); track action.status) {
              <button mat-stroked-button type="button" (click)="setStatus(action.status)">{{ action.label }}</button>
            }
            @if (tournament.status === 'Cancelled') {
              <button mat-flat-button color="primary" type="button" (click)="restore()">Khôi phục</button>
            }
            <button mat-stroked-button type="button" (click)="copyOpen.set(true)">Nhân bản</button>
          </div>
        }
        <article class="panel">
          <div class="page-head">
            <h2>Đăng ký</h2>
            <div class="actions">
              @if (auth.canWrite() && (tournament.status === 'RegistrationOpen' || tournament.status === 'RegistrationClosed')) {
                <button mat-stroked-button type="button" (click)="addOpen.set(true)">Thêm cơ thủ</button>
              }
              @if (auth.canWrite()) { <button mat-flat-button color="primary" type="button" [disabled]="selected().size === 0" (click)="confirmSelected()">Xác nhận đã chọn</button> }
            </div>
          </div>
          <div class="row">
            <mat-form-field class="grow" appearance="outline">
              <mat-label>Tìm đăng ký</mat-label>
              <input matInput [formControl]="search" (keyup.enter)="loadRegistrations()">
            </mat-form-field>
          </div>
          <table>
            <thead><tr><th></th><th>Cơ thủ</th><th>Liên hệ</th><th>Trạng thái</th><th class="actions">Thao tác</th></tr></thead>
            <tbody>
              @for (row of registrations(); track row.id) {
                <tr>
                  <td>@if (auth.canWrite()) { <input type="checkbox" [checked]="selected().has(row.id)" (change)="toggle(row.id)"> }</td>
                  <td>{{ row.playerName }} <span class="muted">{{ row.playerCode }} · {{ rankLabel[row.rankLevel] || row.rankLevel }}</span></td>
                  <td>{{ row.phone }}<br>{{ row.clubName }}</td>
                  <td><span [class]="chip(row.status)">{{ statusLabel[row.status] }}</span> @if (row.waitlistOrder) { <span class="muted">#{{ row.waitlistOrder }}</span> }</td>
                  <td class="actions">
                    @if (auth.canWrite()) {
                      @if (row.status === 'Pending' || row.status === 'Waitlisted') {
                        <button mat-button type="button" (click)="act(row, 'confirm')">Xác nhận</button>
                        <button mat-button type="button" (click)="act(row, 'reject')">Từ chối</button>
                      }
                      @if (row.status === 'Confirmed' && tournament.requirePayment) {
                        <button mat-button type="button" (click)="act(row, 'pay')">Đã thu phí</button>
                      }
                      @if (row.status !== 'Cancelled' && row.status !== 'Rejected') {
                        <button mat-button type="button" (click)="act(row, 'cancel')">Hủy suất</button>
                      }
                    }
                  </td>
                </tr>
              } @empty { <tr><td colspan="5" class="muted">Chưa có đăng ký.</td></tr> }
            </tbody>
          </table>
          <p class="muted">Suất đã xác nhận và đã thanh toán chiếm chỗ. Người đăng ký khi đã đủ suất vào danh sách chờ. Hủy suất không tự kéo người chờ lên.</p>
        </article>
        <article class="panel">
          <div class="page-head">
            <h2>Bảng xếp hạng</h2>
          </div>
          <table>
            <thead><tr><th class="num">#</th><th>Cơ thủ</th><th>Hạng hiện tại</th><th class="num">Điểm cá nhân</th><th class="num">Cộng trừ giải này</th><th class="num">Trận</th><th class="num">T-H-B</th><th class="num">Frame</th><th class="num">Điểm bảng</th></tr></thead>
            <tbody>
              @for (row of standings(); track row.playerId) {
                <tr>
                  <td class="num">{{ row.place }}</td>
                  <td>{{ row.playerName }} <span class="muted">{{ row.playerCode }}</span></td>
                  <td>{{ row.scoreRank }}</td>
                  <td class="num">{{ row.rating }}</td>
                  <td class="num">{{ signed(row.ratingDelta) }}</td>
                  <td class="num">{{ row.played }}</td>
                  <td class="num">{{ row.wins }}-{{ row.draws }}-{{ row.losses }}</td>
                  <td class="num">{{ row.framesWon }}-{{ row.framesLost }} ({{ row.frameDifference }})</td>
                  <td class="num"><b>{{ row.tablePoints }}</b></td>
                </tr>
              } @empty { <tr><td colspan="9" class="muted">Chưa có cơ thủ chính thức.</td></tr> }
            </tbody>
          </table>
        </article>
        <article class="panel">
          <div class="page-head">
            <h2>Trận đấu</h2>
            <div class="actions">
              @if (auth.canScore() && tournament.status === 'InProgress') {
                <button mat-stroked-button type="button" (click)="matchOpen.set(true)">Thêm trận</button>
              }
              @if (auth.canWrite() && tournament.status === 'InProgress') {
                <button mat-stroked-button type="button" (click)="generate()">Tạo lịch vòng tròn</button>
              }
            </div>
          </div>
          <table>
            <thead><tr><th class="num">Vòng</th><th>Cặp đấu lúc thi đấu</th><th class="num">Tỷ số</th><th>Quan hệ</th><th class="num">Cộng trừ điểm</th><th>Trạng thái</th><th class="actions">Thao tác</th></tr></thead>
            <tbody>
              @for (match of matches(); track match.id) {
                <tr>
                  <td class="num">{{ match.roundNumber }}@if (match.tableName) { <span class="muted"> · {{ match.tableName }}</span> }</td>
                  <td>
                    {{ match.playerAName }} ({{ match.playerARank }} {{ match.playerARating }})
                    <br>{{ match.playerBName }} ({{ match.playerBRank }} {{ match.playerBRating }})
                    @if (match.suggestedHandicap) { <div class="muted">Gợi ý chấp {{ match.suggestedHandicap }} frame</div> }
                  </td>
                  <td class="num">@if (match.status === 'Scheduled') { — } @else { {{ match.scoreA }}-{{ match.scoreB }} }</td>
                  <td>@if (match.rankRelation) { {{ relationLabel[match.rankRelation] }} · lệch {{ match.rankGap }} } @else { — }</td>
                  <td class="num">@if (match.status === 'Completed' && !match.isDraw) { {{ signed(match.ratingDeltaA) }} / {{ signed(match.ratingDeltaB) }} } @else { — }</td>
                  <td><span [class]="chip(match.status)">{{ matchStatusLabel[match.status] }}</span></td>
                  <td class="actions">
                    @if (auth.canScore() && tournament.status === 'InProgress') {
                      <button mat-button type="button" (click)="openScore(match)">Nhập tỷ số</button>
                    }
                  </td>
                </tr>
              } @empty { <tr><td colspan="7" class="muted">Chưa có trận. Bắt đầu giải rồi tạo lịch hoặc thêm trận.</td></tr> }
            </tbody>
          </table>
        </article>
        <article class="panel">
          <h2>Lịch sử thi đấu</h2>
          <p class="muted">Mỗi dòng là một trận đã có kết quả. Hạng là hạng lúc vào trận. Cộng trừ là điểm cá nhân của cơ thủ đó.</p>
          <table>
            <thead><tr><th>Cơ thủ</th><th>Đối thủ</th><th>Hạng lúc đấu</th><th class="num">Tỷ số</th><th>Quan hệ</th><th class="num">Cộng trừ</th><th class="num">Điểm trước</th><th class="num">Điểm sau</th></tr></thead>
            <tbody>
              @for (row of history(); track row.key) {
                <tr>
                  <td>{{ row.playerName }}</td>
                  <td>{{ row.opponentName }}</td>
                  <td>{{ row.playerRank }} gặp {{ row.opponentRank }}</td>
                  <td class="num">{{ row.scoreFor }}-{{ row.scoreAgainst }}</td>
                  <td>{{ row.relation }}</td>
                  <td class="num">{{ signed(row.delta) }}</td>
                  <td class="num">{{ row.ratingBefore }}</td>
                  <td class="num">{{ row.ratingAfter }}</td>
                </tr>
              } @empty { <tr><td colspan="8" class="muted">Chưa có trận được tính điểm.</td></tr> }
            </tbody>
          </table>
        </article>
        @if (copyOpen()) {
          <app-form-dialog title="Nhân bản giải" (closed)="copyOpen.set(false)">
            <form class="form-grid" [formGroup]="copyForm" (ngSubmit)="duplicate()">
              <mat-form-field appearance="outline"><mat-label>Mã bản sao</mat-label><input matInput formControlName="code"></mat-form-field>
              <mat-form-field appearance="outline"><mat-label>Tên bản sao</mat-label><input matInput formControlName="name"></mat-form-field>
              <div class="span-2 actions">
                <button mat-flat-button color="primary" type="submit">Nhân bản</button>
                <button mat-button type="button" (click)="copyOpen.set(false)">Đóng</button>
              </div>
            </form>
          </app-form-dialog>
        }
        @if (addOpen()) {
          <app-form-dialog title="Thêm cơ thủ vào giải" (closed)="addOpen.set(false)">
            <form class="form-grid" [formGroup]="addForm" (ngSubmit)="addPlayer()">
              <mat-form-field class="span-2" appearance="outline">
                <mat-label>Cơ thủ trong danh bạ</mat-label>
                <mat-select formControlName="playerId">
                  @for (player of players(); track player.id) {
                    <mat-option [value]="player.id">{{ player.fullName }} · {{ player.phone }}</mat-option>
                  }
                </mat-select>
              </mat-form-field>
              <mat-checkbox class="span-2" formControlName="autoConfirm">Xác nhận ngay nếu còn suất</mat-checkbox>
              <div class="span-2 actions">
                <button mat-flat-button color="primary" type="submit">Thêm</button>
                <button mat-button type="button" (click)="addOpen.set(false)">Đóng</button>
              </div>
            </form>
          </app-form-dialog>
        }
        @if (matchOpen()) {
          <app-form-dialog title="Thêm trận" (closed)="matchOpen.set(false)">
            <form class="form-grid" [formGroup]="matchForm" (ngSubmit)="addMatch()">
              <mat-form-field appearance="outline">
                <mat-label>Cơ thủ A</mat-label>
                <mat-select formControlName="playerAId">
                  @for (row of standings(); track row.playerId) { <mat-option [value]="row.playerId">{{ row.playerName }}</mat-option> }
                </mat-select>
              </mat-form-field>
              <mat-form-field appearance="outline">
                <mat-label>Cơ thủ B</mat-label>
                <mat-select formControlName="playerBId">
                  @for (row of standings(); track row.playerId) { <mat-option [value]="row.playerId">{{ row.playerName }}</mat-option> }
                </mat-select>
              </mat-form-field>
              <mat-form-field appearance="outline"><mat-label>Vòng</mat-label><input matInput type="number" formControlName="roundNumber"></mat-form-field>
              <mat-form-field appearance="outline"><mat-label>Bàn</mat-label><input matInput formControlName="tableName"></mat-form-field>
              <div class="span-2 actions">
                <button mat-flat-button color="primary" type="submit">Thêm trận</button>
                <button mat-button type="button" (click)="matchOpen.set(false)">Đóng</button>
              </div>
            </form>
          </app-form-dialog>
        }
        @if (scoringMatch(); as match) {
          <app-form-dialog title="Nhập tỷ số" (closed)="scoringId.set(null)">
            <form class="form-grid" [formGroup]="scoreForm" (ngSubmit)="saveScore(match)">
              <mat-form-field appearance="outline"><mat-label>{{ match.playerAName }}</mat-label><input matInput type="number" formControlName="scoreA"></mat-form-field>
              <mat-form-field appearance="outline"><mat-label>{{ match.playerBName }}</mat-label><input matInput type="number" formControlName="scoreB"></mat-form-field>
              <div class="span-2 actions">
                <button mat-flat-button color="primary" type="submit">Lưu tỷ số</button>
                <button mat-button type="button" (click)="walkover(match, match.playerAId)">{{ match.playerAName }} thắng do bỏ cuộc</button>
                <button mat-button type="button" (click)="walkover(match, match.playerBId)">{{ match.playerBName }} thắng do bỏ cuộc</button>
                <button mat-button type="button" (click)="scoringId.set(null)">Đóng</button>
              </div>
            </form>
          </app-form-dialog>
        }
        <article class="panel">
          <h2>Nhật ký</h2>
          @for (log of logs(); track log.id) {
            <p>{{ log.createdAt | date:'dd/MM HH:mm' }} · {{ log.actorName || 'Hệ thống' }} · {{ log.summary }}</p>
          } @empty { <p class="muted">Chưa có hoạt động.</p> }
        </article>
      </section>
    }
  `,
})
export class TournamentDetailComponent {
  readonly auth = inject(AuthService);
  private readonly api = inject(ApiService);
  private readonly route = inject(ActivatedRoute);
  private readonly snack = inject(MatSnackBar);
  readonly item = signal<Tournament | null>(null);
  readonly registrations = signal<Registration[]>([]);
  readonly players = signal<Player[]>([]);
  readonly logs = signal<AuditItem[]>([]);
  readonly matches = signal<MatchItem[]>([]);
  readonly standings = signal<StandingRow[]>([]);
  readonly rules = signal<RankScoreRule[]>([]);
  readonly history = computed(() => this.matches()
    .filter(match => match.status === 'Completed' && !match.isDraw)
    .flatMap(match => [
      this.historyRow(match, true),
      this.historyRow(match, false),
    ]));
  readonly scoringId = signal<string | null>(null);
  readonly copyOpen = signal(false);
  readonly addOpen = signal(false);
  readonly matchOpen = signal(false);
  readonly scoringMatch = computed(() => this.matches().find(match => match.id === this.scoringId()) ?? null);
  readonly selected = signal<Set<string>>(new Set());
  readonly search = inject(FormBuilder).nonNullable.control('');
  readonly addForm = inject(FormBuilder).nonNullable.group({ playerId: ['', Validators.required], autoConfirm: [true] });
  readonly copyForm = inject(FormBuilder).nonNullable.group({ code: ['', Validators.required], name: ['', Validators.required] });
  readonly matchForm = inject(FormBuilder).nonNullable.group({
    playerAId: ['', Validators.required],
    playerBId: ['', Validators.required],
    roundNumber: [1, Validators.required],
    tableName: [''],
  });
  readonly scoreForm = inject(FormBuilder).nonNullable.group({ scoreA: [0, Validators.required], scoreB: [0, Validators.required] });
  readonly statusLabel = statusLabel;
  readonly matchStatusLabel = matchStatusLabel;
  readonly disciplineLabel = disciplineLabel;
  readonly formatLabel = formatLabel;
  readonly winLabel = winLabel;
  readonly rankLabel = rankLabel;
  readonly relationLabel = relationLabel;
  readonly chip = chipClass;

  constructor() {
    this.reload();
    this.api.players().subscribe(page => this.players.set(page.items));
  }

  criteriaText(tournament: Tournament): string {
    return tournament.rules.rankingCriteria.map(item => criteriaLabel[item] ?? item).join(' → ');
  }

  transitions(status: string): { status: string; label: string }[] {
    const map: Record<string, { status: string; label: string }[]> = {
      Draft: [{ status: 'RegistrationOpen', label: 'Mở đăng ký' }, { status: 'Cancelled', label: 'Hủy giải' }],
      RegistrationOpen: [{ status: 'RegistrationClosed', label: 'Đóng đăng ký' }, { status: 'Draft', label: 'Về nháp' }, { status: 'Cancelled', label: 'Hủy giải' }],
      RegistrationClosed: [{ status: 'RegistrationOpen', label: 'Mở lại đăng ký' }, { status: 'InProgress', label: 'Bắt đầu giải' }, { status: 'Cancelled', label: 'Hủy giải' }],
      InProgress: [{ status: 'Completed', label: 'Kết thúc' }, { status: 'RegistrationClosed', label: 'Quay lại trước giờ đấu' }, { status: 'Cancelled', label: 'Hủy giải' }],
      Completed: [{ status: 'InProgress', label: 'Mở lại để chỉnh' }],
    };
    return map[status] ?? [];
  }

  reload(): void {
    const id = this.route.snapshot.paramMap.get('id')!;
    this.api.tournament(id).subscribe(value => this.item.set(value));
    this.loadRegistrations();
    this.api.activity(id).subscribe(value => this.logs.set(value));
    this.api.matches(id).subscribe(value => this.matches.set(value));
    this.api.standings(id).subscribe(value => this.standings.set(value));
    this.api.scoreRules().subscribe(value => this.rules.set(value));
  }

  signed(value: number): string {
    return signedPoints(value);
  }

  private historyRow(match: MatchItem, playerA: boolean) {
    const delta = playerA ? match.ratingDeltaA : match.ratingDeltaB;
    const before = playerA ? match.playerARating : match.playerBRating;
    return {
      key: `${match.id}-${playerA ? 'a' : 'b'}`,
      playerName: playerA ? match.playerAName : match.playerBName,
      opponentName: playerA ? match.playerBName : match.playerAName,
      playerRank: playerA ? match.playerARank : match.playerBRank,
      opponentRank: playerA ? match.playerBRank : match.playerARank,
      scoreFor: playerA ? match.scoreA : match.scoreB,
      scoreAgainst: playerA ? match.scoreB : match.scoreA,
      relation: match.rankRelation ? `${relationLabel[match.rankRelation] || match.rankRelation} · lệch ${match.rankGap}` : '—',
      delta,
      ratingBefore: before,
      ratingAfter: Math.round((before + delta) * 10) / 10,
    };
  }

  generate(): void {
    const current = this.item();
    if (!current) return;
    this.api.generateRoundRobin(current.id).subscribe({
      next: () => this.reload(),
      error: err => this.snack.open(errorText(err), 'Đóng', { duration: 4000 }),
    });
  }

  addMatch(): void {
    const current = this.item();
    if (!current || this.matchForm.invalid) return;
    this.api.createMatch(current.id, this.matchForm.getRawValue()).subscribe({
      next: () => { this.matchOpen.set(false); this.reload(); },
      error: err => this.snack.open(errorText(err), 'Đóng', { duration: 4000 }),
    });
  }

  openScore(match: MatchItem): void {
    this.scoringId.set(match.id);
    this.scoreForm.setValue({ scoreA: match.scoreA, scoreB: match.scoreB });
  }

  saveScore(match: MatchItem): void {
    const current = this.item();
    if (!current) return;
    const { scoreA, scoreB } = this.scoreForm.getRawValue();
    this.api.recordMatch(current.id, match.id, { scoreA, scoreB, walkover: false, winnerPlayerId: null, version: match.version }).subscribe({
      next: () => { this.scoringId.set(null); this.reload(); },
      error: err => this.snack.open(errorText(err), 'Đóng', { duration: 4000 }),
    });
  }

  walkover(match: MatchItem, winnerPlayerId: string): void {
    const current = this.item();
    if (!current) return;
    this.api.recordMatch(current.id, match.id, { scoreA: 0, scoreB: 0, walkover: true, winnerPlayerId, version: match.version }).subscribe({
      next: () => { this.scoringId.set(null); this.reload(); },
      error: err => this.snack.open(errorText(err), 'Đóng', { duration: 4000 }),
    });
  }

  loadRegistrations(): void {
    const id = this.route.snapshot.paramMap.get('id')!;
    this.api.registrations(id, this.search.value).subscribe(value => this.registrations.set(value));
  }

  setStatus(status: string): void {
    const current = this.item();
    if (!current) return;
    this.api.changeStatus(current.id, status, current.version).subscribe({
      next: () => this.reload(),
      error: err => this.snack.open(errorText(err), 'Đóng', { duration: 4000 }),
    });
  }

  restore(): void {
    const current = this.item();
    if (!current) return;
    this.api.restore(current.id, current.version).subscribe({
      next: () => this.reload(),
      error: err => this.snack.open(errorText(err), 'Đóng', { duration: 4000 }),
    });
  }

  duplicate(): void {
    const current = this.item();
    if (!current || this.copyForm.invalid) return;
    const { code, name } = this.copyForm.getRawValue();
    this.api.duplicate(current.id, code, name).subscribe({
      next: () => { this.copyOpen.set(false); this.snack.open('Đã tạo bản sao ở trạng thái nháp.', 'Đóng', { duration: 3000 }); },
      error: err => this.snack.open(errorText(err), 'Đóng', { duration: 4000 }),
    });
  }

  addPlayer(): void {
    const current = this.item();
    if (!current || this.addForm.invalid) return;
    const { playerId, autoConfirm } = this.addForm.getRawValue();
    this.api.addRegistration(current.id, playerId, autoConfirm).subscribe({
      next: () => { this.addOpen.set(false); this.addForm.reset({ playerId: '', autoConfirm: true }); this.reload(); },
      error: err => this.snack.open(errorText(err), 'Đóng', { duration: 4000 }),
    });
  }

  act(row: Registration, action: 'confirm' | 'reject' | 'cancel' | 'pay'): void {
    const current = this.item();
    if (!current) return;
    this.api.registrationAction(current.id, row.id, action).subscribe({
      next: () => this.reload(),
      error: err => this.snack.open(errorText(err), 'Đóng', { duration: 4000 }),
    });
  }

  toggle(id: string): void {
    this.selected.update(set => {
      const next = new Set(set);
      if (next.has(id)) next.delete(id); else next.add(id);
      return next;
    });
  }

  confirmSelected(): void {
    const current = this.item();
    if (!current) return;
    this.api.confirmMany(current.id, [...this.selected()]).subscribe({
      next: result => {
        this.snack.open(`Đã xác nhận ${result.confirmed}, bỏ qua ${result.skipped}.`, 'Đóng', { duration: 3000 });
        this.selected.set(new Set());
        this.reload();
      },
      error: err => this.snack.open(errorText(err), 'Đóng', { duration: 4000 }),
    });
  }
}
