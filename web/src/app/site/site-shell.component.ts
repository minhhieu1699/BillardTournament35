import { Component, signal } from '@angular/core';
import { RouterLink, RouterLinkActive, RouterOutlet } from '@angular/router';

@Component({
  selector: 'app-site-shell',
  imports: [RouterOutlet, RouterLink, RouterLinkActive],
  template: `
    <div class="site" [class.dark]="dark()">
      <header class="site-header">
        <div class="site-header-inner">
          <a class="site-brand" routerLink="/">
            <span class="site-mark" aria-hidden="true"></span>
            <span><b>CUE</b><small>Billiards</small></span>
          </a>
          <nav class="site-nav" aria-label="Chính">
            <a routerLink="/" routerLinkActive="active" [routerLinkActiveOptions]="{ exact: true }">Tổng Quan</a>
            <a routerLink="/league-details" routerLinkActive="active">Bảng xếp hạng</a>
            <a routerLink="/match-results" routerLinkActive="active">Lịch thi đấu</a>
            <a routerLink="/players" routerLinkActive="active">Cơ thủ</a>
            <a routerLink="/teams" routerLinkActive="active">CLB</a>
            <a routerLink="/tournaments" routerLinkActive="active">Giải đấu</a>
            <a routerLink="/news" routerLinkActive="active">Điều lệ</a>
            <a routerLink="/manage">Quản lý giải đấu</a>
          </nav>
          <button class="site-theme" type="button" (click)="toggle()" [attr.aria-label]="dark() ? 'Chuyển giao diện sáng' : 'Chuyển giao diện tối'">
            {{ dark() ? '☾' : '☀' }}
          </button>
        </div>
      </header>
      <main class="site-main"><router-outlet /></main>
      <nav class="site-dock" aria-label="Điều hướng điện thoại">
        <a routerLink="/" routerLinkActive="active" [routerLinkActiveOptions]="{ exact: true }">Tổng quan</a>
        <button type="button" (click)="sheet.set(sheet() === 'play' ? '' : 'play')">Giải đấu</button>
        <a routerLink="/players" routerLinkActive="active">Cơ thủ</a>
        <button type="button" (click)="sheet.set(sheet() === 'more' ? '' : 'more')">Thêm</button>
      </nav>
      @if (sheet()) {
        <div class="site-sheet">
          @if (sheet() === 'play') {
            <a routerLink="/match-results" (click)="sheet.set('')">Lịch thi đấu</a>
            <a routerLink="/league-details" (click)="sheet.set('')">Bảng xếp hạng</a>
            <a routerLink="/manage" (click)="sheet.set('')">Quản lý giải đấu</a>
          } @else {
            <a routerLink="/teams" (click)="sheet.set('')">CLB</a>
            <a routerLink="/tournaments" (click)="sheet.set('')">Giải đấu</a>
            <a routerLink="/news" (click)="sheet.set('')">Điều lệ</a>
          }
        </div>
      }
    </div>
  `,
})
export class SiteShellComponent {
  readonly dark = signal(localStorage.getItem('cue.theme') === 'dark');
  readonly sheet = signal('');

  toggle(): void {
    this.dark.update(value => !value);
    localStorage.setItem('cue.theme', this.dark() ? 'dark' : 'light');
  }
}
