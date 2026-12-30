$ErrorActionPreference = 'Stop'
$api = 'http://localhost:5080'

function Invoke-Api {
  param($Method, $Path, $Body, $Token)
  $headers = @{}
  if ($Token) { $headers.Authorization = "Bearer $Token" }
  $params = @{
    Method = $Method
    Uri = "$api$Path"
    Headers = $headers
  }
  if ($null -ne $Body) {
    $params.ContentType = 'application/json; charset=utf-8'
    $params.Body = ($Body | ConvertTo-Json -Depth 8 -Compress)
  }
  return Invoke-RestMethod @params
}

$login = Invoke-Api Post '/api/auth/login' @{ email = 'admin@billiards.local'; password = 'Admin123!' }
$token = $login.accessToken

$clubNames = @(
  @{ name = 'CLB Hồ Gươm'; city = 'Hà Nội' },
  @{ name = 'CLB Sông Hồng'; city = 'Hà Nội' },
  @{ name = 'CLB Ba Đình'; city = 'Hà Nội' },
  @{ name = 'CLB Cầu Giấy'; city = 'Hà Nội' },
  @{ name = 'CLB Hà Đông'; city = 'Hà Nội' }
)
$clubs = @()
foreach ($club in $clubNames) {
  $clubs += Invoke-Api Post '/api/clubs' $club $token
}

$roster = @(
  @{ rank = 'H'; level = 'Beginner'; seed = 620; name = 'Phạm Văn Hùng' },
  @{ rank = 'H'; level = 'Beginner'; seed = 635; name = 'Nguyễn Thị Lan' },
  @{ rank = 'H'; level = 'Beginner'; seed = 648; name = 'Trần Đức Anh' },
  @{ rank = 'H'; level = 'Beginner'; seed = 660; name = 'Lê Minh Tuấn' },
  @{ rank = 'H'; level = 'Beginner'; seed = 672; name = 'Hoàng Văn Nam' },
  @{ rank = 'H'; level = 'Beginner'; seed = 684; name = 'Đỗ Thị Hoa' },
  @{ rank = 'H'; level = 'Beginner'; seed = 691; name = 'Vũ Quang Huy' },
  @{ rank = 'H'; level = 'Beginner'; seed = 698; name = 'Bùi Thanh Tùng' },
  @{ rank = 'G'; level = 'Beginner'; seed = 710; name = 'Ngô Văn Phúc' },
  @{ rank = 'G'; level = 'Beginner'; seed = 728; name = 'Đặng Thị Mai' },
  @{ rank = 'G'; level = 'Beginner'; seed = 746; name = 'Phan Quốc Bảo' },
  @{ rank = 'G'; level = 'Beginner'; seed = 764; name = 'Lý Hoàng Long' },
  @{ rank = 'G'; level = 'Beginner'; seed = 782; name = 'Mai Thị Ngọc' },
  @{ rank = 'G'; level = 'Intermediate'; seed = 805; name = 'Trịnh Văn Sơn' },
  @{ rank = 'G'; level = 'Intermediate'; seed = 828; name = 'Cao Minh Đức' },
  @{ rank = 'G'; level = 'Intermediate'; seed = 860; name = 'Dương Thị Hạnh' },
  @{ rank = 'F'; level = 'Intermediate'; seed = 910; name = 'Hồ Văn Khánh' },
  @{ rank = 'F'; level = 'Intermediate'; seed = 932; name = 'Tạ Thị Thu' },
  @{ rank = 'F'; level = 'Intermediate'; seed = 954; name = 'Lâm Quốc Việt' },
  @{ rank = 'F'; level = 'Intermediate'; seed = 976; name = 'Chu Văn Đạt' },
  @{ rank = 'F'; level = 'Intermediate'; seed = 998; name = 'Đinh Thị Yến' },
  @{ rank = 'F'; level = 'Intermediate'; seed = 1025; name = 'Tô Minh Quân' },
  @{ rank = 'F'; level = 'Intermediate'; seed = 1060; name = 'Hà Văn Thành' },
  @{ rank = 'E'; level = 'Intermediate'; seed = 1110; name = 'Kiều Thị Nhung' },
  @{ rank = 'E'; level = 'Intermediate'; seed = 1135; name = 'Ông Văn Tài' },
  @{ rank = 'E'; level = 'Advanced'; seed = 1160; name = 'Lương Hoàng Hải' },
  @{ rank = 'E'; level = 'Advanced'; seed = 1188; name = 'Triệu Thị Vân' },
  @{ rank = 'E'; level = 'Advanced'; seed = 1215; name = 'Thái Văn Cường' },
  @{ rank = 'E'; level = 'Advanced'; seed = 1242; name = 'La Thị Kim' },
  @{ rank = 'E'; level = 'Advanced'; seed = 1270; name = 'Quách Minh Trí' },
  @{ rank = 'D'; level = 'Advanced'; seed = 1310; name = 'Vương Văn Lộc' },
  @{ rank = 'D'; level = 'Advanced'; seed = 1338; name = 'Tiêu Thị Hương' },
  @{ rank = 'D'; level = 'Advanced'; seed = 1366; name = 'Giang Quốc Khải' },
  @{ rank = 'D'; level = 'Advanced'; seed = 1394; name = 'Từ Văn Bình' },
  @{ rank = 'D'; level = 'Advanced'; seed = 1422; name = 'Nghiêm Thị Dung' },
  @{ rank = 'D'; level = 'Advanced'; seed = 1460; name = 'Phùng Hoàng Nam' },
  @{ rank = 'C'; level = 'Advanced'; seed = 1510; name = 'Tăng Văn Hòa' },
  @{ rank = 'C'; level = 'Master'; seed = 1540; name = 'Liễu Thị Phương' },
  @{ rank = 'C'; level = 'Master'; seed = 1572; name = 'Sầm Quốc Thịnh' },
  @{ rank = 'C'; level = 'Master'; seed = 1605; name = 'Kha Văn Dũng' },
  @{ rank = 'C'; level = 'Master'; seed = 1638; name = 'Âu Thị Loan' },
  @{ rank = 'C'; level = 'Master'; seed = 1670; name = 'Vi Hoàng Phúc' },
  @{ rank = 'B'; level = 'Master'; seed = 1710; name = 'Thạch Văn Sơn' },
  @{ rank = 'B'; level = 'Master'; seed = 1745; name = 'Lục Thị Hằng' },
  @{ rank = 'B'; level = 'Master'; seed = 1780; name = 'Ma Quốc Việt' },
  @{ rank = 'B'; level = 'Professional'; seed = 1820; name = 'Nông Văn Kiên' },
  @{ rank = 'B'; level = 'Professional'; seed = 1865; name = 'Giáp Thị Thanh' },
  @{ rank = 'A'; level = 'Professional'; seed = 1910; name = 'Uông Minh Đức' },
  @{ rank = 'A'; level = 'Professional'; seed = 1960; name = 'Yên Văn Hoàng' },
  @{ rank = 'A'; level = 'Professional'; seed = 2020; name = 'Kim Thị Ánh' }
)

if ($roster.Count -ne 50) { throw "Roster must have 50 players, got $($roster.Count)." }

$players = @()
for ($i = 0; $i -lt $roster.Count; $i++) {
  $row = $roster[$i]
  $club = $clubs[$i % $clubs.Count]
  $created = Invoke-Api Post '/api/players' @{
    fullName = $row.name
    phone = ('0912{0:D6}' -f (100000 + $i))
    address = 'Hà Nội'
    clubId = $club.id
    rankLevel = $row.level
  } $token
  $players += [pscustomobject]@{
    id = $created.id
    name = $row.name
    rank = $row.rank
    seed = [decimal]$row.seed
    rating = [decimal]$created.rating
  }
}

$sql = New-Object System.Collections.Generic.List[string]
foreach ($player in $players) {
  $sql.Add(('UPDATE "Players" SET "RatingSeed" = {0}, "Rating" = {0}, "ScoreRank" = ''{1}'' WHERE "Id" = ''{2}'';' -f $player.seed, $player.rank, $player.id))
}
$sql -join "`n" | docker exec -i billiards-postgres psql -U billiards -d billiards | Out-Null

$tournament = Invoke-Api Post '/api/tournaments' @{
  code = 'TEST-50'
  name = 'Giải kiểm thử 50 cơ thủ'
  organizer = 'Ban tổ chức kiểm thử'
  venue = 'Nhà thi đấu Cầu Giấy'
  startDate = '2026-12-28'
  endDate = '2026-12-30'
  registrationDeadline = '2026-12-27'
  maxPlayers = 64
  discipline = 'Pool9'
  format = 'RoundRobin'
  lawText = "Giải kiểm thử 50 cơ thủ tranh một danh hiệu.`nCùng hạng không chấp. Lệch 1 hạng chấp 2 bi. Lệch 2 hạng chấp 3 bi.`nKhông xếp cặp lệch quá 2 hạng. Ưu tiên trận cùng hạng.`nRace đến 7. Thắng được 2 điểm bảng, thua 0 điểm."
  isPublic = $true
  requirePayment = $false
  rules = @{
    winCondition = 'RaceTo'
    targetValue = 7
    allowDraw = $false
    qualifiersPerGroup = 8
    winPoints = 2
    drawPoints = 1
    lossPoints = 0
    forfeitOutcome = 'OpponentWins'
    noShowOutcome = 'OpponentWins'
    rankingCriteria = @('Points', 'Wins', 'FrameDifference', 'FramesWon')
  }
} $token

$tournament = Invoke-Api Post "/api/tournaments/$($tournament.id)/status" @{ status = 'RegistrationOpen'; version = $tournament.version } $token
foreach ($player in $players) {
  Invoke-Api Post "/api/tournaments/$($tournament.id)/registrations" @{ playerId = $player.id; autoConfirm = $true } $token | Out-Null
}
$tournament = Invoke-Api Get "/api/tournaments/$($tournament.id)" $null $token
$tournament = Invoke-Api Post "/api/tournaments/$($tournament.id)/status" @{ status = 'RegistrationClosed'; version = $tournament.version } $token
$tournament = Invoke-Api Post "/api/tournaments/$($tournament.id)/status" @{ status = 'InProgress'; version = $tournament.version } $token

$rankOrder = @{ H = 0; G = 1; F = 2; E = 3; D = 4; C = 5; B = 6; A = 7 }
function Get-Handicap([string]$a, [string]$b) {
  $gap = [math]::Abs($rankOrder[$a] - $rankOrder[$b])
  if ($gap -eq 0) { return 0 }
  if ($gap -eq 1) { return 2 }
  if ($gap -eq 2) { return 3 }
  throw "Rank gap $gap is too large."
}

$pairs = New-Object System.Collections.Generic.List[object]
$byRank = $players | Group-Object rank
foreach ($group in $byRank) {
  $members = @($group.Group)
  for ($i = 0; $i -lt $members.Count; $i++) {
    $pairs.Add(@{ a = $members[$i]; b = $members[($i + 1) % $members.Count]; kind = 'same' })
    if ($members.Count -ge 4) {
      $pairs.Add(@{ a = $members[$i]; b = $members[($i + 2) % $members.Count]; kind = 'same' })
    }
  }
}

$ranks = @('H', 'G', 'F', 'E', 'D', 'C', 'B', 'A')
for ($r = 0; $r -lt $ranks.Count - 1; $r++) {
  $left = @(($players | Where-Object rank -eq $ranks[$r]))
  $right = @(($players | Where-Object rank -eq $ranks[$r + 1]))
  $count = [math]::Min(3, [math]::Min($left.Count, $right.Count))
  for ($i = 0; $i -lt $count; $i++) {
    $pairs.Add(@{ a = $left[$i]; b = $right[$i]; kind = 'near' })
  }
}
for ($r = 0; $r -lt $ranks.Count - 2; $r++) {
  $left = @(($players | Where-Object rank -eq $ranks[$r]))
  $right = @(($players | Where-Object rank -eq $ranks[$r + 2]))
  $pairs.Add(@{ a = $left[0]; b = $right[0]; kind = 'far' })
}

$seen = @{}
$unique = @()
foreach ($pair in $pairs) {
  if ($pair.a.id -eq $pair.b.id) { continue }
  $key = (@($pair.a.id, $pair.b.id) | Sort-Object) -join ':'
  if ($seen.ContainsKey($key)) { continue }
  $seen[$key] = $true
  $unique += $pair
}

$sameCount = @($unique | Where-Object kind -eq 'same').Count
$crossCount = $unique.Count - $sameCount
if ($sameCount -le $crossCount) { throw "Same-rank matches must outnumber cross-rank matches." }

$round = 1
$recorded = 0
foreach ($pair in $unique) {
  $handicap = Get-Handicap $pair.a.rank $pair.b.rank
  $match = Invoke-Api Post "/api/tournaments/$($tournament.id)/matches" @{
    playerAId = $pair.a.id
    playerBId = $pair.b.id
    roundNumber = $round
    tableName = "Chấp $handicap bi"
  } $token

  $strongerIsA = $pair.a.seed -ge $pair.b.seed
  $upset = (($recorded + $round) % 5) -eq 0
  $aWins = if ($upset) { -not $strongerIsA } else { $strongerIsA }
  if ($pair.a.seed -eq $pair.b.seed) { $aWins = ($recorded % 2) -eq 0 }
  $loserScore = 2 + ($recorded % 5)
  if ($loserScore -gt 6) { $loserScore = 6 }
  $scoreA = if ($aWins) { 7 } else { $loserScore }
  $scoreB = if ($aWins) { $loserScore } else { 7 }

  Invoke-Api Post "/api/tournaments/$($tournament.id)/matches/$($match.id)/result" @{
    scoreA = $scoreA
    scoreB = $scoreB
    walkover = $false
    version = $match.version
  } $token | Out-Null

  $recorded++
  if ($recorded % 8 -eq 0) { $round++ }
}

$tournament = Invoke-Api Get "/api/tournaments/$($tournament.id)" $null $token
$tournament = Invoke-Api Post "/api/tournaments/$($tournament.id)/status" @{ status = 'Completed'; version = $tournament.version } $token

$standings = Invoke-Api Get "/api/public/tournaments/$($tournament.id)/standings" $null $null
$matches = Invoke-Api Get "/api/public/tournaments/$($tournament.id)/matches" $null $null
$ratings = Invoke-Api Get '/api/public/players' $null $null

[pscustomobject]@{
  tournamentId = $tournament.id
  players = $players.Count
  matches = @($matches).Count
  sameRank = $sameCount
  crossRank = $crossCount
  champion = $standings[0].playerName
  championPoints = $standings[0].tablePoints
  ratedPlayers = @($ratings | Where-Object { $_.matchesPlayed -gt 0 }).Count
} | ConvertTo-Json
