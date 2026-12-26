# HƯỚNG DẪN TRIỂN KHAI HỆ THỐNG – BTL QUẢN LÝ GIAO HÀNG ĐỒ ĂN (FOOD DELIVERY)

Tài liệu này hướng dẫn cài đặt, cấu hình và vận hành hệ thống Backend **BTL_QLGiaoHangDoAn** (.NET 9, ASP.NET Core Web API, SQL Server Express, Redis) bằng **Docker Compose** kết hợp với SQL Server Express trên Windows.

---

## 1. Yêu cầu môi trường cài đặt

- **Hệ điều hành:** Windows 10/11 (64-bit) đã bật WSL 2.
- **.NET SDK:** `.NET 9.0 SDK` (nếu chạy trực tiếp bằng Visual Studio 2022 hoặc CLI).
- **IDE (tùy chọn phát triển):** Visual Studio 2022 (hỗ trợ .NET 9).
- **Cơ sở dữ liệu:** SQL Server Express (`MSSQL$SQLEXPRESS`) đang chạy trên Windows và đã có sẵn database `BTL_QLGiaoHangDoAn` (14 bảng nghiệp vụ).
- **Container:** Docker Desktop for Windows (đi kèm `docker compose` v2).

---

## 2. Cấu hình SQL Server Express trên Windows (kết nối từ Docker)

Vì container API chạy trên nền Linux (`.NET 9`), ứng dụng **không thể** dùng Windows Authentication (`Trusted_Connection=True`). Cần thực hiện 4 bước sau một lần duy nhất:

1. **Bật chế độ Mixed Mode Authentication:**
   - Mở SQL Server Management Studio (SSMS) -> chuột phải vào Server -> **Properties** -> **Security** -> chọn **SQL Server and Windows Authentication mode** -> OK.
2. **Tạo tài khoản SQL Login riêng (KHÔNG dùng `sa`):**
   - Trong SSMS -> **Security -> Logins -> New Login**:
     - Login name: ví dụ `TaiKhoan_GiaoHang` (chọn *SQL Server authentication*, đặt mật khẩu mạnh).
     - **User Mapping:** chọn database `BTL_QLGiaoHangDoAn` và cấp quyền tối thiểu cần thiết (`db_datareader`, `db_datawriter`).
3. **Bật TCP/IP và cố định cổng `1433`:**
   - Mở **SQL Server Configuration Manager** -> **SQL Server Network Configuration** -> **Protocols for SQLEXPRESS**:
     - Bật **TCP/IP = Enabled**.
     - Chuột phải **TCP/IP -> Properties -> IP Addresses -> mục IPAll**: xóa trống `TCP Dynamic Ports`, điền `TCP Port = 1433`.
   - Khởi động lại dịch vụ **`SQL Server (SQLEXPRESS)`**.
4. **Mở Windows Defender Firewall cho cổng `1433`:**
   - Tạo Inbound Rule cho phép **TCP Port `1433`** trên mạng nội bộ/Private để container Docker kết nối qua `host.docker.internal,1433`.

---

## 3. Tạo và cấu hình file `.env`

Tại thư mục gốc dự án (cùng cấp với `docker-compose.yml`), sao chép file mẫu `.env.example` thành `.env`:

```powershell
Copy-Item .env.example .env
```

Mở file `.env` và điền các giá trị phù hợp:

```env
ASPNETCORE_ENVIRONMENT=Production

SQL_HOST=host.docker.internal
SQL_PORT=1433
SQL_DATABASE=BTL_QLGiaoHangDoAn
SQL_USER=TaiKhoan_GiaoHang
SQL_PASSWORD=<MAT_KHAU_SQL_LOGIN_CUA_BAN>

JWT_SECRET_KEY=<CHUOI_BI_MAT_NGAU_NHIEN_TOI_THIEU_32_KY_TU>
JWT_ISSUER=BTL_QLGiaoHangDoAn.API
JWT_AUDIENCE=BTL_QLGiaoHangDoAn.Client
JWT_ACCESS_TOKEN_MINUTES=15
JWT_REFRESH_TOKEN_DAYS=7

CORS_ORIGIN_0=http://localhost:3000
CORS_ORIGIN_1=http://localhost:5500
CORS_ORIGIN_2=http://127.0.0.1:5500
```

> **Lưu ý bảo mật:** File `.env` đã được khai báo trong `.gitignore` và `.dockerignore`. **Tuyệt đối không commit file `.env`** hoặc mật khẩu thật lên GitHub.

---

## 4. Khởi động Docker Desktop và các lệnh Docker Compose

1. Mở ứng dụng **Docker Desktop** và chờ đến khi trạng thái báo **Engine running** (góc dưới bên trái màu xanh).
2. Mở PowerShell tại thư mục gốc dự án (`d:\C#\BTL_QLGiaoHangDoAn`) và sử dụng các lệnh sau:

| Mục đích | Lệnh thực hiện |
|---|---|
| Kiểm tra cấu hình `docker-compose.yml` + `.env` | `docker compose config --quiet` |
| Build image mới và khởi chạy toàn bộ (API + Redis) | `docker compose up --build -d` |
| Khởi chạy (không cần build lại image) | `docker compose up -d` |
| Xem trạng thái các container | `docker compose ps` |
| Xem log realtime của API | `docker compose logs -f api` |
| Xem log của Redis | `docker compose logs -f redis` |
| Khởi động lại service API | `docker compose restart api` |
| Dừng các container (giữ container) | `docker compose stop` |
| Dừng và gỡ container (vẫn giữ volume `redis-data`, `api-logs`) | `docker compose down` |

---

## 5. Địa chỉ truy cập API và Health Check

Hệ thống đã tách riêng cổng giữa Visual Studio và Docker để có thể chạy song song không xung đột:

| Môi trường | Địa chỉ gốc | Ghi chú |
|---|---|---|
| **Docker Compose (`Production`)** | `http://localhost:5291` | Ánh xạ host `5291` -> container `8080`. Swagger tắt mặc định trong Production. |
| **Visual Studio 2022 (`Development`)** | `http://localhost:5290` | Có Swagger UI tại `http://localhost:5290/swagger`. |

**Các endpoint kiểm tra sức khỏe (Health Check):**
- Tổng hợp (SQL Server + Redis): `GET http://localhost:5291/health`
- Liveness / Readiness: `GET http://localhost:5291/health/live` và `GET http://localhost:5291/health/ready`
- Kiểm tra nhanh SQL Server: `GET http://localhost:5291/api/health/database`

Ví dụ kiểm tra nhanh bằng PowerShell:
```powershell
Invoke-RestMethod http://localhost:5291/health | ConvertTo-Json -Depth 4
```
Kết quả đạt chuẩn khi `status` là **`Healthy`** ở cả `sqlserver` và `redis`.

---

## 6. Cách kiểm tra Redis và SQL Server

### Kiểm tra Redis container
```powershell
# 1. Ping Redis
docker exec fooddelivery-redis redis-cli ping
# Kết quả mong đợi: PONG

# 2. Xem danh sách các key Cache / Streams đang có trong Redis
docker exec fooddelivery-redis redis-cli KEYS "fooddelivery:*"

# 3. Kiểm tra Consumer Group của Redis Streams Notification
docker exec fooddelivery-redis redis-cli XINFO GROUPS fooddelivery:notifications:stream
```

### Kiểm tra SQL Server
- Gọi `GET http://localhost:5291/health` và xác nhận check `sqlserver` trả về `Healthy`.
- Kiểm tra dịch vụ trên Windows: `Get-Service MSSQL$SQLEXPRESS` phải có trạng thái `Running`.
- Kiểm tra cổng `1433` đang lắng nghe: `Get-NetTCPConnection -LocalPort 1433 -State Listen`.

---

## 7. Xử lý các lỗi triển khai thường gặp

| Triệu chứng / Lỗi | Nguyên nhân thường gặp | Cách xử lý |
|---|---|---|
| `Failed to bind to address ... address already in use` | Hai tiến trình dùng chung 1 cổng (ví dụ cùng chạy cổng `5290`). | Docker đã cấu hình cổng `5291`, Visual Studio dùng cổng `5290`. Kiểm tra tiến trình đang chiếm cổng bằng `Get-NetTCPConnection -LocalPort 5291`. |
| `Login failed for user` hoặc lỗi `SSPI` | SQL Server chưa bật Mixed Mode hoặc sai `SQL_USER` / `SQL_PASSWORD` trong `.env`. | Bật Mixed Mode trong SSMS, khởi động lại `MSSQL$SQLEXPRESS`, kiểm tra lại `SQL_USER`/`SQL_PASSWORD` trong `.env`. |
| `A network-related or instance-specific error` | Chưa bật TCP/IP cổng `1433` cho `SQLEXPRESS` hoặc Windows Firewall chặn Docker. | Bật TCP/IP cổng tĩnh `1433` trong SQL Server Configuration Manager, restart SQL Server, mở Firewall TCP `1433`. |
| `docker compose` báo thiếu `SQL_PASSWORD` hoặc `JWT_SECRET_KEY` | Chưa tạo file `.env` hoặc chưa điền đủ biến bắt buộc. | Tạo `.env` từ `.env.example` và điền đầy đủ giá trị. |
| `docker: command not found` trên PowerShell | PowerShell mở trước khi cài Docker Desktop nên chưa nhận `PATH`. | Đóng và mở lại cửa sổ PowerShell mới sau khi cài Docker Desktop. |
| `redis` báo `Degraded` / `Unhealthy` trên `/health` | Container `fooddelivery-redis` bị dừng hoặc đang khởi động lại. | Chạy `docker compose ps` và `docker compose up -d redis`. Lưu ý API có cơ chế fallback an toàn nên không bị sập khi Redis gián đoạn. |

---

## 8. Lưu ý bảo mật, sao lưu và bảo vệ dữ liệu

1. **Bảo vệ bí mật:**
   - Không commit `.env`, không hardcode mật khẩu SQL Server hay `JWT_SECRET_KEY` trong `Dockerfile`, `docker-compose.yml` hay mã nguồn.
   - Đổi `JWT_SECRET_KEY` định kỳ và dùng chuỗi ngẫu nhiên tối thiểu 32 ký tự.
   - Không bật Swagger công khai khi triển khai môi trường `Production`.
2. **Bảo vệ nguyên tắc đặc quyền tối thiểu:**
   - Container `fooddelivery-api` chạy bằng non-root user `app`.
   - Tài khoản SQL Login chỉ cấp quyền trên đúng database `BTL_QLGiaoHangDoAn`, không dùng `sa`.
3. **Sao lưu dữ liệu (Backup):**
   - **SQL Server:** Định kỳ tạo bản sao lưu `.bak` cho database `BTL_QLGiaoHangDoAn` qua SSMS (*Tasks -> Back Up...*) hoặc lệnh `BACKUP DATABASE`.
   - **Docker Volumes:** Không chạy `docker compose down -v` trên môi trường đang lưu dữ liệu vì cờ `-v` sẽ xóa named volumes (`redis-data`, `api-logs`).
   - **Migration an toàn:** Container không tự động chạy EF Core Migration hoặc Seed Data khi khởi động nhằm tránh rủi ro thay đổi schema/dữ liệu ngoài ý muốn.
