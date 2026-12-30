export const apiUrl =
  location.hostname === 'localhost' || location.hostname === '127.0.0.1'
    ? 'http://localhost:5080'
    : '';

export interface AuthUser {
  userId: string;
  email: string;
  fullName: string;
  roles: string[];
}

export interface LoginResponse {
  accessToken: string;
  user: AuthUser;
}

export interface Page<T> {
  items: T[];
  total: number;
  pageNumber: number;
  pageSize: number;
}

export interface Rules {
  winCondition: string;
  targetValue: number;
  allowDraw: boolean;
  qualifiersPerGroup: number;
  winPoints: number;
  drawPoints: number;
  lossPoints: number;
  forfeitOutcome: string;
  noShowOutcome: string;
  rankingCriteria: string[];
}

export interface Tournament {
  id: string;
  code: string;
  name: string;
  bannerUrl?: string;
  organizer: string;
  venue: string;
  startDate: string;
  endDate: string;
  registrationDeadline: string;
  maxPlayers: number;
  discipline: string;
  format: string;
  lawText?: string;
  entryFee?: number;
  requirePayment: boolean;
  isPublic: boolean;
  status: string;
  occupied: number;
  pending: number;
  waitlisted: number;
  rejected: number;
  rules: Rules;
  version: number;
}

export interface TournamentListItem {
  id: string;
  code: string;
  name: string;
  organizer: string;
  venue: string;
  startDate: string;
  endDate: string;
  discipline: string;
  format: string;
  status: string;
  maxPlayers: number;
  occupied: number;
  pending: number;
  waitlisted: number;
  isPublic: boolean;
  version: number;
}

export interface Player {
  id: string;
  code: string;
  fullName: string;
  avatarUrl?: string;
  dateOfBirth?: string;
  phone: string;
  address?: string;
  clubId?: string;
  clubName?: string;
  rankLevel: string;
  rating: number;
  scoreRank: string;
  tournamentsJoined: number;
  titles: { title: string; year?: number }[];
  version: number;
}

export interface Club {
  id: string;
  name: string;
  city?: string;
  playerCount: number;
}

export interface RankLevelConfig {
  id: string;
  code: string;
  name: string;
  seedRating: number;
  sortOrder: number;
  playerCount: number;
}

export interface ScoreRankConfig {
  id: string;
  code: string;
  name: string;
  minRating: number;
  sortOrder: number;
  playerCount: number;
}

export interface RankScoreRule {
  id: string;
  relation: string;
  rankGap: number;
  winnerPoints: number;
  loserPoints: number;
}

export interface Registration {
  id: string;
  playerId: string;
  playerCode: string;
  playerName: string;
  phone: string;
  clubName?: string;
  rankLevel: string;
  status: string;
  waitlistOrder?: number;
  createdAt: string;
  confirmedAt?: string;
  version: number;
}

export interface AppUser {
  id: string;
  email: string;
  fullName: string;
  phone?: string;
  isActive: boolean;
  roles: string[];
}

export interface Dashboard {
  tournamentTotal: number;
  draft: number;
  registrationOpen: number;
  upcoming: number;
  inProgress: number;
  completed: number;
  playerTotal: number;
  registrationPending: number;
  registrationConfirmed: number;
  registrationWaitlisted: number;
  activeTournaments: TournamentListItem[];
}

export interface PublicTournament {
  id: string;
  code: string;
  name: string;
  organizer: string;
  venue: string;
  startDate: string;
  endDate: string;
  registrationDeadline: string;
  discipline: string;
  format: string;
  status: string;
  maxPlayers: number;
  occupied: number;
  waitlisted: number;
  entryFee?: number;
  requirePayment: boolean;
  lawText?: string;
}

export interface MatchItem {
  id: string;
  tournamentId: string;
  roundNumber: number;
  tableName?: string;
  status: string;
  playerAId: string;
  playerAName: string;
  playerARank: string;
  playerARating: number;
  playerBId: string;
  playerBName: string;
  playerBRank: string;
  playerBRating: number;
  scoreA: number;
  scoreB: number;
  winnerPlayerId?: string;
  isDraw: boolean;
  ratingDeltaA: number;
  ratingDeltaB: number;
  suggestedHandicap: number;
  rankRelation?: string;
  rankGap: number;
  playedAt?: string;
  version: number;
}

export interface StandingRow {
  place: number;
  playerId: string;
  playerCode: string;
  playerName: string;
  scoreRank: string;
  rating: number;
  played: number;
  wins: number;
  losses: number;
  draws: number;
  framesWon: number;
  framesLost: number;
  frameDifference: number;
  tablePoints: number;
  ratingDelta: number;
}

export interface RatingHistoryItem {
  matchId: string;
  tournamentId: string;
  tournamentName: string;
  playedAt: string;
  opponentName: string;
  scoreFor: number;
  scoreAgainst: number;
  ratingBefore: number;
  delta: number;
  ratingAfter: number;
  rankBefore: string;
  rankAfter: string;
}

export interface PublicPlayerRating {
  id: string;
  code: string;
  fullName: string;
  clubName?: string;
  scoreRank: string;
  rating: number;
  matchesPlayed: number;
  wins: number;
}

export interface PublicNews {
  id: string;
  title: string;
  body?: string;
  date: string;
  venue: string;
}

export interface RankMove {
  playerId: string;
  playerName: string;
  rankBefore: string;
  rankAfter: string;
  delta: number;
  playedAt: string;
  tournamentName: string;
}

export interface PublicOverview {
  seasonYear: number;
  yearCount: number;
  clubCount: number;
  playerCount: number;
  tournamentCount: number;
  matchTotal: number;
  matchCompleted: number;
  matchUpcoming: number;
  featuredPlayers: PublicPlayerRating[];
  rankMoves: RankMove[];
  tournaments: PublicTournament[];
  news: PublicNews[];
}

export interface PublicScheduleItem {
  id: string;
  tournamentId: string;
  tournamentName: string;
  roundNumber: number;
  tableName?: string;
  status: string;
  playerAName: string;
  playerARank: string;
  playerBName: string;
  playerBRank: string;
  scoreA: number;
  scoreB: number;
  ratingDeltaA: number;
  ratingDeltaB: number;
  playedAt?: string;
}

export interface PublicClubCard {
  id: string;
  name: string;
  city?: string;
  playerCount: number;
  averageRating: number;
}

export interface PublicClubDetail extends PublicClubCard {
  players: { id: string; code: string; fullName: string; scoreRank: string; rating: number }[];
}

export interface PublicPlayerDetail {
  id: string;
  code: string;
  fullName: string;
  clubId?: string;
  clubName?: string;
  rankLevel: string;
  scoreRank: string;
  rating: number;
  matchesPlayed: number;
  wins: number;
  losses: number;
  history: RatingHistoryItem[];
}

export interface AuditItem {
  id: string;
  action: string;
  summary: string;
  createdAt: string;
  actorName?: string;
}

export function errorText(error: unknown): string {
  const body = (error as { error?: { title?: string } })?.error;
  return body?.title || 'Không thực hiện được thao tác.';
}
