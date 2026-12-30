import { Component, inject, signal } from '@angular/core';
import { FormBuilder, ReactiveFormsModule, Validators } from '@angular/forms';
import { MatButtonModule } from '@angular/material/button';
import { MatFormFieldModule } from '@angular/material/form-field';
import { MatInputModule } from '@angular/material/input';
import { MatSelectModule } from '@angular/material/select';
import { MatSnackBar, MatSnackBarModule } from '@angular/material/snack-bar';
import { ApiService } from '../core/api.service';
import { AuthService } from '../core/auth.service';
import { RankLevelConfig, RankScoreRule, ScoreRankConfig, errorText } from '../core/models';
import { FormDialogComponent } from '../form-dialog.component';

@Component({
  selector: 'app-ranks',
  imports: [ReactiveFormsModule, MatButtonModule, MatFormFieldModule, MatInputModule, MatSelectModule, MatSnackBarModule, FormDialogComponent],
  template: `
    <section class="page">
      <div class="page-head">
        <div>
          <h1>Cấp độ và hạng</h1>
          <p class="muted">Cấp độ dùng khi tạo cơ thủ và quyết định điểm khởi tạo. Hạng lấy theo mốc điểm hiện tại. Danh mục tính điểm quyết định điểm cộng khi thắng và điểm trừ khi thua, theo cùng hạng, thắng người hạng cao hơn hoặc thắng người hạng thấp hơn. Đổi danh mục sẽ tính lại điểm của các trận đã có kết quả.</p>
        </div>
      </div>

      <article class="panel">
        <div class="page-head">
          <h2>Cấp độ</h2>
          @if (auth.canWrite()) { <button mat-flat-button color="primary" type="button" (click)="startLevel()">Thêm cấp độ</button> }
        </div>
        @if (editingLevel()) {
          <app-form-dialog [title]="levelId ? 'Sửa cấp độ' : 'Thêm cấp độ'" (closed)="editingLevel.set(false)">
            <form class="form-grid" [formGroup]="levelForm" (ngSubmit)="saveLevel()">
              <mat-form-field appearance="outline"><mat-label>Mã</mat-label><input matInput formControlName="code"></mat-form-field>
              <mat-form-field appearance="outline"><mat-label>Tên</mat-label><input matInput formControlName="name"></mat-form-field>
              <mat-form-field appearance="outline"><mat-label>Điểm khởi tạo</mat-label><input matInput type="number" formControlName="seedRating"></mat-form-field>
              <mat-form-field appearance="outline"><mat-label>Thứ tự</mat-label><input matInput type="number" formControlName="sortOrder"></mat-form-field>
              <div class="span-2 actions">
                <button mat-flat-button color="primary" type="submit">Lưu cấp độ</button>
                <button mat-button type="button" (click)="editingLevel.set(false)">Đóng</button>
              </div>
            </form>
          </app-form-dialog>
        }
        <table>
          <thead><tr><th>Mã</th><th>Tên</th><th class="num">Điểm khởi tạo</th><th class="num">Thứ tự</th><th class="num">Cơ thủ</th><th class="actions">Thao tác</th></tr></thead>
          <tbody>
            @for (level of levels(); track level.id) {
              <tr>
                <td>{{ level.code }}</td>
                <td>{{ level.name }}</td>
                <td class="num">{{ level.seedRating }}</td>
                <td class="num">{{ level.sortOrder }}</td>
                <td class="num">{{ level.playerCount }}</td>
                <td class="actions">
                  @if (auth.canWrite()) {
                    <button mat-button type="button" (click)="editLevel(level)">Sửa</button>
                    <button mat-button type="button" (click)="removeLevel(level)">Xóa</button>
                  }
                </td>
              </tr>
            } @empty { <tr><td colspan="6" class="muted">Chưa có cấp độ.</td></tr> }
          </tbody>
        </table>
      </article>

      <article class="panel">
        <div class="page-head">
          <h2>Hạng</h2>
          @if (auth.canWrite()) { <button mat-flat-button color="primary" type="button" (click)="startRank()">Thêm hạng</button> }
        </div>
        @if (editingRank()) {
          <app-form-dialog [title]="rankId ? 'Sửa hạng' : 'Thêm hạng'" (closed)="editingRank.set(false)">
            <form class="form-grid" [formGroup]="rankForm" (ngSubmit)="saveRank()">
              <mat-form-field appearance="outline"><mat-label>Mã</mat-label><input matInput formControlName="code"></mat-form-field>
              <mat-form-field appearance="outline"><mat-label>Tên</mat-label><input matInput formControlName="name"></mat-form-field>
              <mat-form-field appearance="outline"><mat-label>Điểm tối thiểu</mat-label><input matInput type="number" formControlName="minRating"></mat-form-field>
              <mat-form-field appearance="outline"><mat-label>Thứ tự, số lớn hơn là hạng cao hơn</mat-label><input matInput type="number" formControlName="sortOrder"></mat-form-field>
              <div class="span-2 actions">
                <button mat-flat-button color="primary" type="submit">Lưu hạng</button>
                <button mat-button type="button" (click)="editingRank.set(false)">Đóng</button>
              </div>
            </form>
          </app-form-dialog>
        }
        <table>
          <thead><tr><th>Mã</th><th>Tên</th><th class="num">Từ điểm</th><th class="num">Thứ tự</th><th class="num">Cơ thủ</th><th class="actions">Thao tác</th></tr></thead>
          <tbody>
            @for (rank of ranks(); track rank.id) {
              <tr>
                <td>{{ rank.code }}</td>
                <td>{{ rank.name }}</td>
                <td class="num">{{ rank.minRating }}</td>
                <td class="num">{{ rank.sortOrder }}</td>
                <td class="num">{{ rank.playerCount }}</td>
                <td class="actions">
                  @if (auth.canWrite()) {
                    <button mat-button type="button" (click)="editRank(rank)">Sửa</button>
                    <button mat-button type="button" (click)="removeRank(rank)">Xóa</button>
                  }
                </td>
              </tr>
            } @empty { <tr><td colspan="6" class="muted">Chưa có hạng.</td></tr> }
          </tbody>
        </table>
      </article>

      <article class="panel">
        <div class="page-head">
          <div>
            <h2>Danh mục tính điểm</h2>
            <p class="muted">Mỗi dòng áp dụng từ số hạng lệch đó trở lên, cho đến khi có dòng lệch lớn hơn. Ví dụ lệch 2 hạng dùng dòng “từ 2 hạng” nếu chưa có dòng riêng cho 3 hạng.</p>
          </div>
          @if (auth.canWrite()) { <button mat-flat-button color="primary" type="button" (click)="startRule()">Thêm mức điểm</button> }
        </div>
        @if (editingRule()) {
          <app-form-dialog [title]="ruleId ? 'Sửa mức điểm' : 'Thêm mức điểm'" (closed)="editingRule.set(false)">
            <form class="form-grid" [formGroup]="ruleForm" (ngSubmit)="saveRule()">
              <mat-form-field appearance="outline">
                <mat-label>Quan hệ hạng</mat-label>
                <mat-select formControlName="relation" (selectionChange)="onRelationChange()">
                  <mat-option value="Same">Cùng hạng</mat-option>
                  <mat-option value="WinnerHigher">Người thắng hạng cao hơn</mat-option>
                  <mat-option value="WinnerLower">Người thắng hạng thấp hơn</mat-option>
                </mat-select>
              </mat-form-field>
              <mat-form-field appearance="outline"><mat-label>Số hạng lệch từ</mat-label><input matInput type="number" formControlName="rankGap"></mat-form-field>
              <mat-form-field appearance="outline"><mat-label>Điểm người thắng</mat-label><input matInput type="number" formControlName="winnerPoints"></mat-form-field>
              <mat-form-field appearance="outline"><mat-label>Điểm người thua</mat-label><input matInput type="number" formControlName="loserPoints"></mat-form-field>
              <div class="span-2 actions">
                <button mat-flat-button color="primary" type="submit">Lưu mức điểm</button>
                <button mat-button type="button" (click)="editingRule.set(false)">Đóng</button>
              </div>
            </form>
          </app-form-dialog>
        }
        <table>
          <thead><tr><th>Quan hệ</th><th class="num">Hạng lệch từ</th><th class="num">Người thắng</th><th class="num">Người thua</th><th class="actions">Thao tác</th></tr></thead>
          <tbody>
            @for (rule of rules(); track rule.id) {
              <tr>
                <td>{{ relationLabel(rule.relation) }}</td>
                <td class="num">{{ rule.rankGap }}</td>
                <td class="num">{{ rule.winnerPoints > 0 ? '+' : '' }}{{ rule.winnerPoints }}</td>
                <td class="num">{{ rule.loserPoints > 0 ? '+' : '' }}{{ rule.loserPoints }}</td>
                <td class="actions">
                  @if (auth.canWrite()) {
                    <button mat-button type="button" (click)="editRule(rule)">Sửa</button>
                    <button mat-button type="button" (click)="removeRule(rule)">Xóa</button>
                  }
                </td>
              </tr>
            } @empty { <tr><td colspan="5" class="muted">Chưa có mức tính điểm.</td></tr> }
          </tbody>
        </table>
      </article>
    </section>
  `,
})
export class RanksComponent {
  readonly auth = inject(AuthService);
  private readonly api = inject(ApiService);
  private readonly snack = inject(MatSnackBar);
  readonly levels = signal<RankLevelConfig[]>([]);
  readonly ranks = signal<ScoreRankConfig[]>([]);
  readonly rules = signal<RankScoreRule[]>([]);
  readonly editingLevel = signal(false);
  readonly editingRank = signal(false);
  readonly editingRule = signal(false);
  readonly levelForm = inject(FormBuilder).nonNullable.group({
    code: ['', Validators.required],
    name: ['', Validators.required],
    seedRating: [1000, Validators.required],
    sortOrder: [1, Validators.required],
  });
  readonly rankForm = inject(FormBuilder).nonNullable.group({
    code: ['', Validators.required],
    name: ['', Validators.required],
    minRating: [0, Validators.required],
    sortOrder: [0, Validators.required],
  });
  readonly ruleForm = inject(FormBuilder).nonNullable.group({
    relation: ['Same', Validators.required],
    rankGap: [0, Validators.required],
    winnerPoints: [8, Validators.required],
    loserPoints: [-8, Validators.required],
  });
  levelId?: string;
  rankId?: string;
  ruleId?: string;

  constructor() { this.load(); }

  load(): void {
    this.api.rankLevels().subscribe(value => this.levels.set(value));
    this.api.scoreRanks().subscribe(value => this.ranks.set(value));
    this.api.scoreRules().subscribe(value => this.rules.set(value));
  }

  relationLabel(relation: string): string {
    if (relation === 'WinnerHigher') return 'Người thắng hạng cao hơn';
    if (relation === 'WinnerLower') return 'Người thắng hạng thấp hơn';
    return 'Cùng hạng';
  }

  onRelationChange(): void {
    if (this.ruleForm.controls.relation.value === 'Same')
      this.ruleForm.controls.rankGap.setValue(0);
    else if (this.ruleForm.controls.rankGap.value < 1)
      this.ruleForm.controls.rankGap.setValue(1);
  }

  startRule(): void {
    this.ruleId = undefined;
    this.ruleForm.reset({ relation: 'Same', rankGap: 0, winnerPoints: 8, loserPoints: -8 });
    this.editingRule.set(true);
  }

  editRule(rule: RankScoreRule): void {
    this.ruleId = rule.id;
    this.ruleForm.setValue({ relation: rule.relation, rankGap: rule.rankGap, winnerPoints: rule.winnerPoints, loserPoints: rule.loserPoints });
    this.editingRule.set(true);
  }

  saveRule(): void {
    if (this.ruleForm.invalid) return;
    this.api.saveScoreRule(this.ruleForm.getRawValue(), this.ruleId).subscribe({
      next: () => { this.editingRule.set(false); this.load(); },
      error: err => this.snack.open(errorText(err), 'Đóng', { duration: 4000 }),
    });
  }

  removeRule(rule: RankScoreRule): void {
    this.api.deleteScoreRule(rule.id).subscribe({
      next: () => this.load(),
      error: err => this.snack.open(errorText(err), 'Đóng', { duration: 4000 }),
    });
  }

  startLevel(): void {
    this.levelId = undefined;
    this.levelForm.reset({ code: '', name: '', seedRating: 1000, sortOrder: this.levels().length + 1 });
    this.editingLevel.set(true);
  }

  editLevel(level: RankLevelConfig): void {
    this.levelId = level.id;
    this.levelForm.setValue({ code: level.code, name: level.name, seedRating: level.seedRating, sortOrder: level.sortOrder });
    this.editingLevel.set(true);
  }

  saveLevel(): void {
    if (this.levelForm.invalid) return;
    this.api.saveRankLevel(this.levelForm.getRawValue(), this.levelId).subscribe({
      next: () => { this.editingLevel.set(false); this.load(); },
      error: err => this.snack.open(errorText(err), 'Đóng', { duration: 4000 }),
    });
  }

  removeLevel(level: RankLevelConfig): void {
    this.api.deleteRankLevel(level.id).subscribe({
      next: () => this.load(),
      error: err => this.snack.open(errorText(err), 'Đóng', { duration: 4000 }),
    });
  }

  startRank(): void {
    this.rankId = undefined;
    const nextOrder = Math.max(0, ...this.ranks().map(item => item.sortOrder)) + 1;
    this.rankForm.reset({ code: '', name: '', minRating: 0, sortOrder: nextOrder });
    this.editingRank.set(true);
  }

  editRank(rank: ScoreRankConfig): void {
    this.rankId = rank.id;
    this.rankForm.setValue({ code: rank.code, name: rank.name, minRating: rank.minRating, sortOrder: rank.sortOrder });
    this.editingRank.set(true);
  }

  saveRank(): void {
    if (this.rankForm.invalid) return;
    this.api.saveScoreRank(this.rankForm.getRawValue(), this.rankId).subscribe({
      next: () => { this.editingRank.set(false); this.load(); },
      error: err => this.snack.open(errorText(err), 'Đóng', { duration: 4000 }),
    });
  }

  removeRank(rank: ScoreRankConfig): void {
    this.api.deleteScoreRank(rank.id).subscribe({
      next: () => this.load(),
      error: err => this.snack.open(errorText(err), 'Đóng', { duration: 4000 }),
    });
  }
}
