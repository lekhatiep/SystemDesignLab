# System Design Lab

Hệ thống bán hàng thu nhỏ, cố tình đặt vào tình huống tải cao và lỗi để học system design. Mỗi kịch bản đi theo 5 bước: dự đoán, tái hiện lỗi, sửa bằng nhiều cách, đo, ghi quyết định.

| Tài liệu | Nội dung |
| --- | --- |
| [Mô tả](docs/Description_SystemDesignLab.md) | Mục tiêu và phạm vi |
| [Kế hoạch](docs/plan_implement.md) | Tiến độ, việc tiếp theo, quy trình đo |
| [Kiến trúc](docs/architecture.md) | Thành phần, dữ liệu, API, môi trường chạy |
| [Quy tắc viết code](docs/coding_rule.md) | Quy tắc code, test và git |

## Kịch bản

| Kịch bản | Trạng thái |
| --- | --- |
| [01. Flash sale](scenarios/01-flash-sale/README.md) | Đang làm |

## Cần có

- Máy ảo Ubuntu đã cài Docker Engine, SSH được từ Windows bằng key
- Trên Windows: Docker CLI kèm plugin Compose và Buildx, k6, .NET SDK 9 và .NET 8 runtime

Các lệnh dưới đây chạy trong **PowerShell trên Windows**, tại thư mục gốc của repo. Ví dụ dùng IP `192.168.78.10`, hãy thay bằng IP máy ảo của bạn.

## Cài lần đầu

1. Trỏ Docker CLI vào máy ảo:

   ```powershell
   docker context create lab --docker "host=ssh://<user>@192.168.78.10"
   docker context use lab
   ```

2. Tạo file cấu hình, rồi đổi `POSTGRES_PASSWORD` trong file `.env`:

   ```powershell
   Copy-Item .env.example .env
   ```

   Mật khẩu chỉ nên gồm chữ và số. PostgreSQL chỉ nhận mật khẩu này khi tạo database lần đầu.

## Chạy

```powershell
docker compose up --build -d
.\scripts\reset.ps1 -Stock 100
```

Lệnh đầu khởi động PostgreSQL, cập nhật schema rồi chạy API. Lệnh sau **xóa mọi đơn hàng** và đặt tồn kho của sản phẩm 1 về 100.

Thử đặt hàng:

```powershell
$api = "http://192.168.78.10:8080"
Invoke-RestMethod "$api/api/orders" -Method Post -ContentType "application/json" -Body '{"productId":1,"quantity":1}'
Invoke-RestMethod "$api/api/products/1"
```

Tồn kho phải còn 99.

## Lệnh thường dùng

| Việc | Lệnh |
| --- | --- |
| Xem trạng thái | `docker compose ps -a` |
| Xem log API | `docker compose logs -f api` |
| Xem CPU, RAM | `docker stats` |
| Mở database | `docker compose exec postgres psql` |
| Kiểm tra dữ liệu sau khi chạy tải | `.\scripts\check.ps1` |
| Dừng, giữ dữ liệu | `docker compose down` |
| Dừng, **xóa hết dữ liệu** | `docker compose down -v` |

Sau khi khởi động lại máy ảo, chạy lại `docker compose up -d`.

Để đổi cách xử lý đặt hàng, sửa `ORDERS_STRATEGY` trong `.env` rồi chạy `docker compose up --build -d`. Tên không hợp lệ thì migration và API sẽ dừng ngay, xem lý do bằng `docker compose logs migrate`.

## Viết code và chạy test

Khi code, API chạy trên Windows và dùng PostgreSQL trong máy ảo. Lưu chuỗi kết nối một lần, ngoài repo:

```powershell
$db = "Host=192.168.78.10;Username=shop;Password=<mật khẩu trong .env>"
dotnet user-secrets set "ConnectionStrings:Shop" "$db;Database=shop" --project src/Shop.Api
dotnet user-secrets set "ConnectionStrings:ShopTest" "$db;Database=shop_test" --project src/Shop.Api
```

Chạy test (cần PostgreSQL đang chạy, test tự tạo database `shop_test`):

```powershell
dotnet test --filter "Category!=Concurrency"
```

Bộ lọc bỏ qua test đồng thời, vì bản gốc Naive có lỗi cố ý nên thường trượt test này. Khi kiểm tra một cách sửa, chạy `dotnet test` không có bộ lọc.

Chạy API trên Windows:

```powershell
dotnet run --project src/Shop.Api -- --environment Development
```

Tạo migration sau khi đổi entity:

```powershell
dotnet tool restore
dotnet ef migrations add <TênMigration> --project src/Shop.Api --output-dir Data/Migrations
```
