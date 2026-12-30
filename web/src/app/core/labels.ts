export const statusLabel: Record<string, string> = {
  Draft: 'Nháp',
  RegistrationOpen: 'Mở đăng ký',
  RegistrationClosed: 'Đã đóng đăng ký',
  InProgress: 'Đang thi đấu',
  Completed: 'Hoàn thành',
  Cancelled: 'Đã hủy',
  Pending: 'Chờ xác nhận',
  Confirmed: 'Đã xác nhận',
  Paid: 'Đã thanh toán',
  Rejected: 'Từ chối',
  Waitlisted: 'Danh sách chờ',
};

export const disciplineLabel: Record<string, string> = {
  Pool8: 'Pool 8 bi',
  Pool9: 'Pool 9 bi',
  Pool10: 'Pool 10 bi',
  Carom3Cushion: 'Carom 3 băng',
  Snooker: 'Snooker',
  Other: 'Khác',
};

export const formatLabel: Record<string, string> = {
  SingleElimination: 'Loại trực tiếp',
  DoubleElimination: 'Loại kép',
  RoundRobin: 'Vòng tròn',
  GroupKnockout: 'Vòng bảng + loại trực tiếp',
};

export const winLabel: Record<string, string> = {
  RaceTo: 'Race đến N',
  BestOf: 'Best of N',
  FirstToPoints: 'Đạt N điểm',
};

export const matchStatusLabel: Record<string, string> = {
  Scheduled: 'Chưa đấu',
  Completed: 'Đã có kết quả',
  Walkover: 'Bỏ cuộc',
};

export const relationLabel: Record<string, string> = {
  Same: 'Cùng hạng',
  WinnerHigher: 'Người thắng hạng cao hơn',
  WinnerLower: 'Người thắng hạng thấp hơn',
};

export function signedPoints(value: number): string {
  return `${value > 0 ? '+' : ''}${value}`;
}

export const rankLabel: Record<string, string> = {
  Beginner: 'Mới chơi',
  Intermediate: 'Trung cấp',
  Advanced: 'Khá',
  Master: 'Bậc thầy',
  Professional: 'Chuyên nghiệp',
};

export const criteriaLabel: Record<string, string> = {
  Points: 'Điểm',
  Wins: 'Số trận thắng',
  Losses: 'Số trận thua',
  Draws: 'Số trận hòa',
  FrameDifference: 'Hiệu frame',
  FramesWon: 'Frame thắng',
  FramesLost: 'Frame thua',
  HeadToHead: 'Đối đầu',
};

export const roleLabel: Record<string, string> = {
  SuperAdmin: 'Quản trị hệ thống',
  TournamentAdmin: 'Ban tổ chức',
  Referee: 'Trọng tài',
  Viewer: 'Người xem',
};

export function chipClass(status: string): string {
  if (status === 'RegistrationOpen' || status === 'Confirmed' || status === 'Paid') return 'chip chip-open';
  if (status === 'InProgress') return 'chip chip-live';
  if (status === 'Pending' || status === 'Waitlisted' || status === 'Scheduled') return 'chip chip-wait';
  if (status === 'Cancelled' || status === 'Rejected' || status === 'Walkover') return 'chip chip-bad';
  return 'chip chip-done';
}
