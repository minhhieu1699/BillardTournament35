import { DatePipe } from '@angular/common';
import { Component, HostListener, computed, input, output, signal } from '@angular/core';
import { RatingHistoryItem } from './core/models';
import { signedPoints } from './core/labels';

export interface HistoryTournament {
  id: string;
  name: string;
  date?: string;
}

@Component({
  selector: 'app-player-history-dialog',
  imports: [DatePipe],
  template: `
    <div class="history-backdrop" (click)="closed.emit()">
      <section class="history-dialog" role="dialog" aria-modal="true" [attr.aria-label]="'Lịch sử ' + playerName()" (click)="$event.stopPropagation()">
        <header>
          <div>
            <p class="history-kicker">Lịch sử cơ thủ</p>
            <h2>{{ playerName() }}</h2>
          </div>
          <button type="button" (click)="closed.emit()">Đóng</button>
        </header>

        @if (selected(); as tournament) {
          <button class="history-back" type="button" (click)="selectedId.set('')">← Danh sách giải</button>
          <h3>{{ tournament.name }}</h3>
          <p class="history-muted">{{ matches().length }} trận · cộng trừ {{ signedPoints(tournamentDelta()) }}</p>
          <div class="history-list">
            @for (row of matches(); track row.matchId) {
              <article>
                <div>
                  <b>vs {{ row.opponentName }}</b>
                  <small>{{ row.playedAt | date:'dd/MM/yyyy' }} · {{ row.scoreFor }}-{{ row.scoreAgainst }} · hạng {{ row.rankBefore }} → {{ row.rankAfter }}</small>
                </div>
                <strong [class.up]="row.delta > 0" [class.down]="row.delta < 0">{{ signedPoints(row.delta) }}</strong>
                <small>{{ row.ratingBefore }} → {{ row.ratingAfter }}</small>
              </article>
            } @empty { <p class="history-muted">Giải này chưa có trận được tính điểm.</p> }
          </div>
        } @else {
          <p class="history-muted">Chọn một giải để xem từng trận.</p>
          <div class="history-list">
            @for (tournament of tournaments(); track tournament.id) {
              <button type="button" (click)="selectedId.set(tournament.id)">
                <span>
                  <b>{{ tournament.name }}</b>
                  <small>{{ tournament.matches }} trận · {{ tournament.wins }} thắng · {{ tournament.date ? (tournament.date | date:'dd/MM/yyyy') : 'Chưa có ngày' }}</small>
                </span>
                <strong [class.up]="tournament.delta > 0" [class.down]="tournament.delta < 0">{{ signedPoints(tournament.delta) }}</strong>
              </button>
            } @empty { <p class="history-muted">Chưa có giải đấu trong lịch sử.</p> }
          </div>
        }
      </section>
    </div>
  `,
})
export class PlayerHistoryDialogComponent {
  readonly playerName = input.required<string>();
  readonly history = input.required<RatingHistoryItem[]>();
  readonly joined = input<HistoryTournament[]>([]);
  readonly closed = output<void>();
  readonly selectedId = signal('');
  readonly signedPoints = signedPoints;

  readonly tournaments = computed(() => {
    const groups = new Map<string, { id: string; name: string; date?: string; matches: number; wins: number; delta: number }>();
    for (const item of this.joined()) {
      groups.set(item.id, { id: item.id, name: item.name, date: item.date, matches: 0, wins: 0, delta: 0 });
    }
    for (const row of this.history()) {
      const current = groups.get(row.tournamentId) ?? { id: row.tournamentId, name: row.tournamentName, date: row.playedAt, matches: 0, wins: 0, delta: 0 };
      current.matches += 1;
      current.wins += row.scoreFor > row.scoreAgainst ? 1 : 0;
      current.delta += row.delta;
      if (!current.date || row.playedAt > current.date) current.date = row.playedAt;
      groups.set(row.tournamentId, current);
    }
    return [...groups.values()].sort((a, b) => (b.date ?? '').localeCompare(a.date ?? ''));
  });

  readonly selected = computed(() => this.tournaments().find(item => item.id === this.selectedId()) ?? null);
  readonly matches = computed(() => this.history()
    .filter(row => row.tournamentId === this.selectedId())
    .sort((a, b) => b.playedAt.localeCompare(a.playedAt)));
  readonly tournamentDelta = computed(() => this.matches().reduce((sum, row) => sum + row.delta, 0));

  @HostListener('document:keydown.escape')
  closeOnEscape(): void {
    this.closed.emit();
  }
}
