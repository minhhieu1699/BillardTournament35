# Billiards Tournament

Hệ thống quản lý giải đấu bi-a. Hiện có đăng nhập và phân quyền, quản lý giải, cơ thủ, đăng ký, nhập tỷ số, bảng xếp hạng giải và điểm cá nhân.

Cơ sở dữ liệu local là **PostgreSQL** (đã chốt thay cho Oracle trong đặc tả gốc). Luật thắng được lưu theo từng giải. Cấp độ và hạng cấu hình trên trang **Cấp độ và hạng**: điểm khởi tạo theo cấp độ, hạng theo mốc điểm. Công thức đổi điểm cá nhân đang là bản tạm: thắng người mạnh hơn hoặc thắng đậm thì đổi điểm nhiều hơn. Trận hòa và trận bỏ cuộc không đổi điểm cá nhân.

## Chạy local

1. `docker compose up -d`
2. `dotnet run --project src/Billiards.Api`
3. API: http://localhost:5080 — Swagger: http://localhost:5080/swagger
4. Web cần Node 22 (Node mặc định trên máy này là 14, không chạy được Angular 19):

```powershell
$env:Path = "$env:USERPROFILE\.local\node-v22.12.0-win-x64;" + $env:Path
cd web
npm start
```

Giao diện: http://localhost:4200

Lần chạy Development tự migrate và tạo tài khoản mẫu:

| Vai trò | Email | Mật khẩu |
|---|---|---|
| Quản trị hệ thống | admin@billiards.local | Admin123! |
| Ban tổ chức | organizer@billiards.local | Organizer123! |
| Trọng tài | referee@billiards.local | Referee123! |
| Người xem | viewer@billiards.local | Viewer123! |

Khóa JWT trong `appsettings.json` chỉ dùng cho máy dev. Đổi trước khi đưa lên môi trường khác.

## Đưa lên Render

Một địa chỉ public phục vụ cả trang Angular và API. Postgres trên Render là database mới, không chứa dữ liệu đang có trên máy này.

1. Đưa repo lên GitHub.
2. Trên [Render](https://dashboard.render.com) chọn **New → Blueprint** và trỏ vào repo này (`render.yaml`).
3. Khi được hỏi `Admin__Password`, đặt mật khẩu quản trị. Email mặc định là `admin@billiards.local`.
4. Sau khi deploy, mở URL `*.onrender.com`. Trang công khai là `/`. Ban tổ chức vào `/manage`.

Gói Free của Render tắt máy sau 15 phút không có người vào, và Postgres miễn phí hết hạn sau 30 ngày.

## Kiểm thử

`dotnet test`
