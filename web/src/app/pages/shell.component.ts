import { Component, inject } from '@angular/core';
import { Router, RouterLink, RouterLinkActive, RouterOutlet } from '@angular/router';
import { MatButtonModule } from '@angular/material/button';
import { MatSidenavModule } from '@angular/material/sidenav';
import { AuthService } from '../core/auth.service';

@Component({
  selector: 'app-shell',
  imports: [RouterOutlet, RouterLink, RouterLinkActive, MatSidenavModule, MatButtonModule],
  template: `
    <mat-sidenav-container class="shell">
      <mat-sidenav [mode]="narrow ? 'over' : 'side'" [opened]="!narrow" #drawer class="side">
        <div class="brand">CUE</div>
        <a routerLink="/manage" routerLinkActive="active" [routerLinkActiveOptions]="{ exact: true }" (click)="close(drawer)">
          <span class="material-icons">dashboard</span> Tổng quan
        </a>
        <a routerLink="/manage/tournaments" routerLinkActive="active" (click)="close(drawer)">
          <span class="material-icons">emoji_events</span> Giải đấu
        </a>
        <a routerLink="/manage/players" routerLinkActive="active" (click)="close(drawer)">
          <span class="material-icons">groups</span> Cơ thủ
        </a>
        <a routerLink="/manage/ranks" routerLinkActive="active" (click)="close(drawer)">
          <span class="material-icons">military_tech</span> Cấp độ và hạng
        </a>
        @if (auth.has('SuperAdmin')) {
          <a routerLink="/manage/users" routerLinkActive="active" (click)="close(drawer)">
            <span class="material-icons">admin_panel_settings</span> Tài khoản
          </a>
        }
        <a routerLink="/" (click)="close(drawer)">
          <span class="material-icons">public</span> Trang công khai
        </a>
      </mat-sidenav>
      <mat-sidenav-content>
        <header class="topbar">
          <button mat-icon-button type="button" (click)="drawer.toggle()" aria-label="Mở menu">
            <span class="material-icons">menu</span>
          </button>
          <div class="row">
            <span>{{ auth.user()?.fullName }}</span>
            <button mat-button type="button" (click)="logout()">Đăng xuất</button>
          </div>
        </header>
        <main class="main"><router-outlet /></main>
      </mat-sidenav-content>
    </mat-sidenav-container>
  `,
})
export class ShellComponent {
  readonly auth = inject(AuthService);
  private readonly router = inject(Router);
  narrow = window.matchMedia('(max-width: 900px)').matches;

  constructor() {
    window.matchMedia('(max-width: 900px)').addEventListener('change', event => this.narrow = event.matches);
  }

  close(drawer: { close: () => void }): void {
    if (this.narrow) drawer.close();
  }

  logout(): void {
    this.auth.logout();
    void this.router.navigateByUrl('/login');
  }
}
