import { Component, inject, signal } from '@angular/core';
import { FormBuilder, ReactiveFormsModule, Validators } from '@angular/forms';
import { ActivatedRoute, Router, RouterLink } from '@angular/router';
import { MatButtonModule } from '@angular/material/button';
import { MatCheckboxModule } from '@angular/material/checkbox';
import { MatFormFieldModule } from '@angular/material/form-field';
import { MatInputModule } from '@angular/material/input';
import { MatSelectModule } from '@angular/material/select';
import { MatSnackBar, MatSnackBarModule } from '@angular/material/snack-bar';
import { ApiService } from '../core/api.service';
import { errorText } from '../core/models';
import { criteriaLabel, disciplineLabel, formatLabel, winLabel } from '../core/labels';

@Component({
  selector: 'app-tournament-editor',
  imports: [ReactiveFormsModule, RouterLink, MatButtonModule, MatFormFieldModule, MatInputModule, MatSelectModule, MatCheckboxModule, MatSnackBarModule],
  template: `
    <section class="page">
      <div class="page-head">
        <h1>{{ id ? 'Sửa giải' : 'Tạo giải' }}</h1>
        <a mat-button routerLink="/manage/tournaments">Quay lại</a>
      </div>
      <form class="panel form-grid" [formGroup]="form" (ngSubmit)="save()">
        <mat-form-field appearance="outline"><mat-label>Mã giải</mat-label><input matInput formControlName="code"></mat-form-field>
        <mat-form-field appearance="outline"><mat-label>Tên giải</mat-label><input matInput formControlName="name"></mat-form-field>
        <mat-form-field appearance="outline"><mat-label>Đơn vị tổ chức</mat-label><input matInput formControlName="organizer"></mat-form-field>
        <mat-form-field appearance="outline"><mat-label>Địa điểm</mat-label><input matInput formControlName="venue"></mat-form-field>
        <mat-form-field appearance="outline"><mat-label>Khai mạc</mat-label><input matInput type="date" formControlName="startDate"></mat-form-field>
        <mat-form-field appearance="outline"><mat-label>Bế mạc</mat-label><input matInput type="date" formControlName="endDate"></mat-form-field>
        <mat-form-field appearance="outline"><mat-label>Hạn đăng ký</mat-label><input matInput type="date" formControlName="registrationDeadline"></mat-form-field>
        <mat-form-field appearance="outline"><mat-label>Số cơ thủ tối đa</mat-label><input matInput type="number" formControlName="maxPlayers"></mat-form-field>
        <mat-form-field appearance="outline">
          <mat-label>Bộ môn</mat-label>
          <mat-select formControlName="discipline">
            @for (item of disciplines; track item) { <mat-option [value]="item">{{ disciplineLabel[item] }}</mat-option> }
          </mat-select>
        </mat-form-field>
        <mat-form-field appearance="outline">
          <mat-label>Thể thức</mat-label>
          <mat-select formControlName="format">
            @for (item of formats; track item) { <mat-option [value]="item">{{ formatLabel[item] }}</mat-option> }
          </mat-select>
        </mat-form-field>
        <mat-form-field appearance="outline" class="span-2"><mat-label>Ảnh banner (URL)</mat-label><input matInput formControlName="bannerUrl"></mat-form-field>
        <mat-form-field appearance="outline" class="span-2"><mat-label>Luật thi đấu</mat-label><textarea matInput rows="3" formControlName="lawText"></textarea></mat-form-field>
        <mat-form-field appearance="outline"><mat-label>Lệ phí</mat-label><input matInput type="number" formControlName="entryFee"></mat-form-field>
        <div class="row">
          <mat-checkbox formControlName="requirePayment">Bắt buộc ghi nhận lệ phí</mat-checkbox>
          <mat-checkbox formControlName="isPublic">Công khai</mat-checkbox>
        </div>
        <h2 class="span-2">Luật tính điểm được lưu cho giải này</h2>
        <p class="muted span-2">Đây là hồ sơ cấu hình, chưa phải công thức chấm trận. Chia nhánh sẽ dùng các giá trị này ở sprint sau. Điểm thắng/hòa/thua mặc định 2/1/0 và có thể sửa.</p>
        <mat-form-field appearance="outline">
          <mat-label>Cách thắng</mat-label>
          <mat-select formControlName="winCondition">
            @for (item of wins; track item) { <mat-option [value]="item">{{ winLabel[item] }}</mat-option> }
          </mat-select>
        </mat-form-field>
        <mat-form-field appearance="outline"><mat-label>Mục tiêu N</mat-label><input matInput type="number" formControlName="targetValue"></mat-form-field>
        <mat-form-field appearance="outline"><mat-label>Số người đi tiếp mỗi bảng</mat-label><input matInput type="number" formControlName="qualifiersPerGroup"></mat-form-field>
        <mat-form-field appearance="outline"><mat-label>Điểm thắng</mat-label><input matInput type="number" formControlName="winPoints"></mat-form-field>
        <mat-form-field appearance="outline"><mat-label>Điểm hòa</mat-label><input matInput type="number" formControlName="drawPoints"></mat-form-field>
        <mat-form-field appearance="outline"><mat-label>Điểm thua</mat-label><input matInput type="number" formControlName="lossPoints"></mat-form-field>
        <mat-checkbox formControlName="allowDraw">Cho phép hòa</mat-checkbox>
        <div class="span-2">
          <p>Thứ tự tiêu chí xếp hạng</p>
          <ol>
            @for (item of criteria(); track item; let i = $index) {
              <li class="row">
                <span>{{ criteriaLabel[item] }}</span>
                <button mat-button type="button" (click)="move(i, -1)" [disabled]="i === 0">Lên</button>
                <button mat-button type="button" (click)="move(i, 1)" [disabled]="i === criteria().length - 1">Xuống</button>
                <button mat-button type="button" (click)="removeCriteria(i)">Bỏ</button>
              </li>
            }
          </ol>
          <div class="row">
            <mat-form-field appearance="outline">
              <mat-label>Thêm tiêu chí</mat-label>
              <mat-select [value]="''" (selectionChange)="addCriteria($event.value)">
                <mat-option value="">Chọn</mat-option>
                @for (item of availableCriteria(); track item) { <mat-option [value]="item">{{ criteriaLabel[item] }}</mat-option> }
              </mat-select>
            </mat-form-field>
          </div>
        </div>
        <div class="span-2 actions">
          <button mat-flat-button color="primary" type="submit" [disabled]="form.invalid">Lưu giải</button>
        </div>
      </form>
    </section>
  `,
})
export class TournamentEditorComponent {
  private readonly api = inject(ApiService);
  private readonly route = inject(ActivatedRoute);
  private readonly router = inject(Router);
  private readonly snack = inject(MatSnackBar);
  readonly id = this.route.snapshot.paramMap.get('id') ?? undefined;
  private version = 0;
  readonly criteria = signal(['Points', 'FrameDifference', 'HeadToHead', 'FramesWon']);
  readonly disciplines = Object.keys(disciplineLabel);
  readonly formats = Object.keys(formatLabel);
  readonly wins = Object.keys(winLabel);
  readonly disciplineLabel = disciplineLabel;
  readonly formatLabel = formatLabel;
  readonly winLabel = winLabel;
  readonly criteriaLabel = criteriaLabel;
  readonly catalog = Object.keys(criteriaLabel);
  readonly form = inject(FormBuilder).nonNullable.group({
    code: ['', Validators.required],
    name: ['', Validators.required],
    organizer: ['', Validators.required],
    venue: ['', Validators.required],
    startDate: ['2026-12-20', Validators.required],
    endDate: ['2026-12-21', Validators.required],
    registrationDeadline: ['2026-12-18', Validators.required],
    maxPlayers: [16, Validators.required],
    discipline: ['Pool9', Validators.required],
    format: ['SingleElimination', Validators.required],
    bannerUrl: [''],
    lawText: [''],
    entryFee: [0],
    requirePayment: [false],
    isPublic: [true],
    winCondition: ['RaceTo', Validators.required],
    targetValue: [7, Validators.required],
    qualifiersPerGroup: [2, Validators.required],
    winPoints: [2, Validators.required],
    drawPoints: [1, Validators.required],
    lossPoints: [0, Validators.required],
    allowDraw: [false],
    forfeitOutcome: ['OpponentWins'],
    noShowOutcome: ['OpponentWins'],
  });

  constructor() {
    if (!this.id) return;
    this.api.tournament(this.id).subscribe(item => {
      this.version = item.version;
      this.criteria.set(item.rules.rankingCriteria);
      this.form.patchValue({ ...item, ...item.rules, entryFee: item.entryFee ?? 0, bannerUrl: item.bannerUrl ?? '', lawText: item.lawText ?? '' });
    });
  }

  availableCriteria(): string[] {
    return this.catalog.filter(item => !this.criteria().includes(item));
  }

  addCriteria(value: string): void {
    if (value) this.criteria.update(list => [...list, value]);
  }

  removeCriteria(index: number): void {
    this.criteria.update(list => list.filter((_, i) => i !== index));
  }

  move(index: number, delta: number): void {
    this.criteria.update(list => {
      const next = [...list];
      const target = index + delta;
      [next[index], next[target]] = [next[target], next[index]];
      return next;
    });
  }

  save(): void {
    const raw = this.form.getRawValue();
    const body = {
      ...raw,
      maxPlayers: Number(raw.maxPlayers),
      entryFee: raw.entryFee ? Number(raw.entryFee) : null,
      bannerUrl: raw.bannerUrl || null,
      lawText: raw.lawText || null,
      version: this.id ? this.version : null,
      rules: {
        winCondition: raw.winCondition,
        targetValue: Number(raw.targetValue),
        allowDraw: raw.allowDraw,
        qualifiersPerGroup: Number(raw.qualifiersPerGroup),
        winPoints: Number(raw.winPoints),
        drawPoints: Number(raw.drawPoints),
        lossPoints: Number(raw.lossPoints),
        forfeitOutcome: raw.forfeitOutcome,
        noShowOutcome: raw.noShowOutcome,
        rankingCriteria: this.criteria(),
      },
    };
    this.api.saveTournament(body, this.id).subscribe({
      next: item => void this.router.navigate(['/manage/tournaments', item.id]),
      error: err => this.snack.open(errorText(err), 'Đóng', { duration: 4000 }),
    });
  }
}
