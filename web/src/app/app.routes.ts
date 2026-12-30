import { Routes } from '@angular/router';
import { authGuard, roleGuard } from './core/auth.guard';
import { LoginComponent } from './pages/login.component';
import { ShellComponent } from './pages/shell.component';
import { DashboardComponent } from './pages/dashboard.component';
import { TournamentsComponent } from './pages/tournaments.component';
import { TournamentEditorComponent } from './pages/tournament-editor.component';
import { TournamentDetailComponent } from './pages/tournament-detail.component';
import { PlayersComponent } from './pages/players.component';
import { RanksComponent } from './pages/ranks.component';
import { UsersComponent } from './pages/users.component';
import { SiteShellComponent } from './site/site-shell.component';
import {
  SiteHomeComponent, SiteNewsComponent, SiteNewsDetailComponent, SitePlayerComponent, SitePlayersComponent,
  SiteScheduleComponent, SiteStandingsComponent, SiteTeamComponent, SiteTeamsComponent, SiteTournamentComponent,
  SiteTournamentsComponent,
} from './site/site-pages.component';

export const routes: Routes = [
  { path: 'login', component: LoginComponent },
  { path: 'live', redirectTo: '', pathMatch: 'full' },
  { path: 'live/:id', redirectTo: 'tournaments/:id' },
  { path: 'tournament-schedule/:id', redirectTo: 'tournaments/:id' },
  {
    path: 'manage',
    component: ShellComponent,
    canActivate: [authGuard],
    children: [
      { path: '', component: DashboardComponent },
      { path: 'tournaments', component: TournamentsComponent },
      { path: 'tournaments/new', component: TournamentEditorComponent },
      { path: 'tournaments/:id', component: TournamentDetailComponent },
      { path: 'tournaments/:id/edit', component: TournamentEditorComponent },
      { path: 'players', component: PlayersComponent },
      { path: 'ranks', component: RanksComponent },
      { path: 'users', component: UsersComponent, canActivate: [roleGuard(['SuperAdmin'])] },
    ],
  },
  {
    path: '',
    component: SiteShellComponent,
    children: [
      { path: '', component: SiteHomeComponent },
      { path: 'league-details', component: SiteStandingsComponent },
      { path: 'match-results', component: SiteScheduleComponent },
      { path: 'players', component: SitePlayersComponent },
      { path: 'players/:id', component: SitePlayerComponent },
      { path: 'teams', component: SiteTeamsComponent },
      { path: 'teams/:id', component: SiteTeamComponent },
      { path: 'tournaments', component: SiteTournamentsComponent },
      { path: 'tournaments/:id', component: SiteTournamentComponent },
      { path: 'news', component: SiteNewsComponent },
      { path: 'news/:id', component: SiteNewsDetailComponent },
    ],
  },
];
