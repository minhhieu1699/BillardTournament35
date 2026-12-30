import { Injectable, inject } from '@angular/core';
import { HttpClient, HttpParams } from '@angular/common/http';
import {
  AppUser, AuditItem, Club, Dashboard, MatchItem, Page, Player, PublicClubCard, PublicClubDetail, PublicOverview, PublicPlayerDetail, PublicPlayerRating, PublicScheduleItem, PublicTournament, RankLevelConfig, RankScoreRule, RatingHistoryItem, Registration, ScoreRankConfig, StandingRow, Tournament, TournamentListItem, apiUrl,
} from './models';

@Injectable({ providedIn: 'root' })
export class ApiService {
  private readonly http = inject(HttpClient);

  dashboard() {
    return this.http.get<Dashboard>(`${apiUrl}/api/dashboard`);
  }

  tournaments(search = '', status = '') {
    let params = new HttpParams().set('pageSize', 50);
    if (search) params = params.set('search', search);
    if (status) params = params.set('status', status);
    return this.http.get<Page<TournamentListItem>>(`${apiUrl}/api/tournaments`, { params });
  }

  tournament(id: string) {
    return this.http.get<Tournament>(`${apiUrl}/api/tournaments/${id}`);
  }

  saveTournament(body: unknown, id?: string) {
    return id
      ? this.http.put<Tournament>(`${apiUrl}/api/tournaments/${id}`, body)
      : this.http.post<Tournament>(`${apiUrl}/api/tournaments`, body);
  }

  changeStatus(id: string, status: string, version: number) {
    return this.http.post<Tournament>(`${apiUrl}/api/tournaments/${id}/status`, { status, version });
  }

  restore(id: string, version: number) {
    return this.http.post<Tournament>(`${apiUrl}/api/tournaments/${id}/restore?version=${version}`, {});
  }

  duplicate(id: string, code: string, name: string) {
    return this.http.post<Tournament>(`${apiUrl}/api/tournaments/${id}/duplicate`, { code, name });
  }

  activity(id: string) {
    return this.http.get<AuditItem[]>(`${apiUrl}/api/tournaments/${id}/activity`);
  }

  registrations(id: string, search = '') {
    const params = search ? new HttpParams().set('search', search) : undefined;
    return this.http.get<Registration[]>(`${apiUrl}/api/tournaments/${id}/registrations`, { params });
  }

  addRegistration(id: string, playerId: string, autoConfirm: boolean) {
    return this.http.post<Registration>(`${apiUrl}/api/tournaments/${id}/registrations`, { playerId, autoConfirm });
  }

  registrationAction(tournamentId: string, id: string, action: 'confirm' | 'reject' | 'cancel' | 'pay') {
    return this.http.post<Registration>(`${apiUrl}/api/tournaments/${tournamentId}/registrations/${id}/${action}`, {});
  }

  confirmMany(tournamentId: string, ids: string[]) {
    return this.http.post<{ confirmed: number; skipped: number }>(`${apiUrl}/api/tournaments/${tournamentId}/registrations/confirm`, { ids });
  }

  players(search = '', rankLevel = '') {
    let params = new HttpParams().set('pageSize', 100);
    if (search) params = params.set('search', search);
    if (rankLevel) params = params.set('rankLevel', rankLevel);
    return this.http.get<Page<Player>>(`${apiUrl}/api/players`, { params });
  }

  savePlayer(body: unknown, id?: string) {
    return id ? this.http.put<Player>(`${apiUrl}/api/players/${id}`, body) : this.http.post<Player>(`${apiUrl}/api/players`, body);
  }

  deletePlayer(id: string) {
    return this.http.delete(`${apiUrl}/api/players/${id}`);
  }

  history(id: string) {
    return this.http.get<{ tournamentId: string; tournamentName: string; tournamentCode: string; status: string; startDate: string }[]>(`${apiUrl}/api/players/${id}/history`);
  }

  clubs() {
    return this.http.get<Club[]>(`${apiUrl}/api/clubs`);
  }

  rankLevels() {
    return this.http.get<RankLevelConfig[]>(`${apiUrl}/api/rank-config/levels`);
  }

  scoreRanks() {
    return this.http.get<ScoreRankConfig[]>(`${apiUrl}/api/rank-config/ranks`);
  }

  scoreRules() {
    return this.http.get<RankScoreRule[]>(`${apiUrl}/api/rank-config/score-rules`);
  }

  publicScoreRules() {
    return this.http.get<RankScoreRule[]>(`${apiUrl}/api/public/score-rules`);
  }

  saveScoreRule(body: unknown, id?: string) {
    return id
      ? this.http.put<RankScoreRule>(`${apiUrl}/api/rank-config/score-rules/${id}`, body)
      : this.http.post<RankScoreRule>(`${apiUrl}/api/rank-config/score-rules`, body);
  }

  deleteScoreRule(id: string) {
    return this.http.delete(`${apiUrl}/api/rank-config/score-rules/${id}`);
  }

  saveRankLevel(body: unknown, id?: string) {
    return id
      ? this.http.put<RankLevelConfig>(`${apiUrl}/api/rank-config/levels/${id}`, body)
      : this.http.post<RankLevelConfig>(`${apiUrl}/api/rank-config/levels`, body);
  }

  deleteRankLevel(id: string) {
    return this.http.delete(`${apiUrl}/api/rank-config/levels/${id}`);
  }

  saveScoreRank(body: unknown, id?: string) {
    return id
      ? this.http.put<ScoreRankConfig>(`${apiUrl}/api/rank-config/ranks/${id}`, body)
      : this.http.post<ScoreRankConfig>(`${apiUrl}/api/rank-config/ranks`, body);
  }

  deleteScoreRank(id: string) {
    return this.http.delete(`${apiUrl}/api/rank-config/ranks/${id}`);
  }

  saveClub(name: string, city: string) {
    return this.http.post<Club>(`${apiUrl}/api/clubs`, { name, city });
  }

  users() {
    return this.http.get<AppUser[]>(`${apiUrl}/api/users`);
  }

  saveUser(body: unknown, id?: string) {
    return id ? this.http.put<AppUser>(`${apiUrl}/api/users/${id}`, body) : this.http.post<AppUser>(`${apiUrl}/api/users`, body);
  }

  publicTournaments() {
    return this.http.get<PublicTournament[]>(`${apiUrl}/api/public/tournaments`);
  }

  publicTournament(id: string) {
    return this.http.get<PublicTournament>(`${apiUrl}/api/public/tournaments/${id}`);
  }

  publicRegister(id: string, body: unknown) {
    return this.http.post<Registration>(`${apiUrl}/api/public/tournaments/${id}/register`, body);
  }

  matches(tournamentId: string) {
    return this.http.get<MatchItem[]>(`${apiUrl}/api/tournaments/${tournamentId}/matches`);
  }

  standings(tournamentId: string) {
    return this.http.get<StandingRow[]>(`${apiUrl}/api/tournaments/${tournamentId}/matches/standings`);
  }

  createMatch(tournamentId: string, body: unknown) {
    return this.http.post<MatchItem>(`${apiUrl}/api/tournaments/${tournamentId}/matches`, body);
  }

  generateRoundRobin(tournamentId: string) {
    return this.http.post<MatchItem[]>(`${apiUrl}/api/tournaments/${tournamentId}/matches/round-robin`, {});
  }

  recordMatch(tournamentId: string, matchId: string, body: unknown) {
    return this.http.post<MatchItem>(`${apiUrl}/api/tournaments/${tournamentId}/matches/${matchId}/result`, body);
  }

  ratingHistory(playerId: string) {
    return this.http.get<RatingHistoryItem[]>(`${apiUrl}/api/players/${playerId}/rating-history`);
  }

  publicMatches(tournamentId: string) {
    return this.http.get<MatchItem[]>(`${apiUrl}/api/public/tournaments/${tournamentId}/matches`);
  }

  publicStandings(tournamentId: string) {
    return this.http.get<StandingRow[]>(`${apiUrl}/api/public/tournaments/${tournamentId}/standings`);
  }

  publicRatings() {
    return this.http.get<PublicPlayerRating[]>(`${apiUrl}/api/public/players`);
  }

  publicOverview() {
    return this.http.get<PublicOverview>(`${apiUrl}/api/public/overview`);
  }

  publicSchedule() {
    return this.http.get<PublicScheduleItem[]>(`${apiUrl}/api/public/schedule`);
  }

  publicClubs() {
    return this.http.get<PublicClubCard[]>(`${apiUrl}/api/public/clubs`);
  }

  publicClub(id: string) {
    return this.http.get<PublicClubDetail>(`${apiUrl}/api/public/clubs/${id}`);
  }

  publicPlayer(id: string) {
    return this.http.get<PublicPlayerDetail>(`${apiUrl}/api/public/players/${id}`);
  }
}
