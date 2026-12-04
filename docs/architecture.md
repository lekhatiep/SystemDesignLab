# Kiến trúc System Design Lab

Tài liệu này mô tả hệ thống gồm những phần nào, chạy ở đâu và nối với nhau ra sao.

- Mục tiêu và phạm vi của lab: [Description_SystemDesignLab.md](Description_SystemDesignLab.md)
- Thứ tự làm và tiến độ: [plan_implement.md](plan_implement.md)
- Quy tắc viết code: [coding_rule.md](coding_rule.md)

> **Trạng thái:** giai đoạn 0 đã xong. Các phần của giai đoạn sau là thiết kế, chưa có code. Khi code khác tài liệu, sửa tài liệu trong cùng commit.
>
> Tài liệu cố ý không mô tả cách sửa lỗi của các kịch bản. Đó là phần người học tự tìm.

## 1. Tổng quan

Hệ thống là một API bán hàng nhỏ chạy trong máy ảo Ubuntu. Công cụ tạo tải chạy trên Windows, tách khỏi hệ thống bị đo.

```mermaid
flowchart LR
    subgraph WIN["Windows (host)"]
        IDE["IDE, Claude CLI"]
        CLI["Docker CLI"]
        K6["k6"]
    end

    subgraph VM["Ubuntu Server VM (VMware)"]
        ENGINE["Docker Engine + Compose"]
        API["Shop.Api<br/>ASP.NET Core 8"]
        PG[("PostgreSQL")]
    end

    IDE --> CLI
    CLI -- "SSH: build, up, logs" --> ENGINE
    K6 -- "HTTP :8080" --> API
    API -- "SQL :5432" --> PG
    ENGINE -. "quản lý" .-> API
    ENGINE -. "quản lý" .-> PG
```

Windows chỉ cần Docker CLI cùng plugin Compose và Buildx. Không cài Docker Desktop, vì nó chạy thêm một máy ảo và có thể bật Hyper-V hoặc WSL2, làm VMware chậm đi.

## 2. Kiến trúc theo giai đoạn

Mỗi thành phần chỉ được thêm khi giai đoạn cần tới.

| Giai đoạn | Thành phần thêm vào | Vai trò |
| --- | --- | --- |
| 0 | Shop.Api, PostgreSQL | Nhận đơn và lưu dữ liệu |
| 1 | k6 | Tạo tải |
| 2 | OpenTelemetry, Aspire Dashboard | Xem trace và metric |
| 3 | Redis, RabbitMQ, Shop.Worker | Cache và xử lý bất đồng bộ |
| 4 | Payment.Mock, Toxiproxy, Polly | Tạo lỗi và chống lỗi |
| 5 | Nginx, nhiều instance Shop.Api | Cân bằng tải và deploy khi có tải |

Kiến trúc khi đủ thành phần:

```mermaid
flowchart LR
    K6["k6"] --> NGINX["Nginx (5)"]
    NGINX --> API1["Shop.Api #1"]
    NGINX --> API2["Shop.Api #2 (5)"]

    API1 & API2 --> TOXI["Toxiproxy (4)"]
    WORKER["Shop.Worker (3)"] --> TOXI

    TOXI --> PG[("PostgreSQL (0)")]
    TOXI --> REDIS[("Redis (3)")]
    TOXI --> MQ["RabbitMQ (3)"]
    TOXI --> PAY["Payment.Mock (4)"]

    API1 & API2 & WORKER -. "trace, metric" .-> OTEL["Aspire Dashboard (2)"]
```

Số trong ngoặc là giai đoạn thêm thành phần đó. Trước giai đoạn 4, các service kết nối thẳng, chưa qua Toxiproxy.

Phân vai khi gây lỗi ở giai đoạn 4:

- **Toxiproxy:** lỗi mạng, như chậm, đứt kết nối, giới hạn băng thông.
- **Payment.Mock:** lỗi nghiệp vụ, như từ chối thanh toán hoặc trả kết quả muộn.
- **Polly:** chỉ để chống lỗi, không dùng để tạo lỗi.

## 3. Cấu trúc code

`Shop.Api` là một ứng dụng duy nhất, chia theo module nghiệp vụ. Không dùng microservices và không chia sẵn thành nhiều project theo tầng.

```text
src/Shop.Api/
├── Program.cs                 # khởi động, đăng ký module
├── ApiErrors.cs               # mã lỗi và cách trả lỗi chung
├── Modules/
│   ├── Catalog/               # sản phẩm
│   ├── Inventory/             # tồn kho
│   └── Orders/
│       ├── OrderEndpoints.cs  # nhận HTTP, trả HTTP
│       ├── Order.cs           # entity
│       └── Strategies/        # các cách xử lý đặt hàng
└── Data/
    ├── ShopDbContext.cs
    └── Migrations/
```

### Đổi cách xử lý bằng cấu hình

Các cách xử lý đặt hàng cùng cài một interface. Biến cấu hình `Orders__Strategy` chọn cách nào được chạy, nên cùng một bài test tải đo được mọi cách.

```mermaid
flowchart LR
    EP["OrderEndpoints"] --> IF["IPlaceOrderStrategy"]
    CFG["Orders__Strategy"] -. "chọn" .-> IF
    IF --> N["Naive<br/>(bản gốc, có lỗi)"]
    IF --> O["Các cách sửa<br/>(người học tự viết)"]
```

Interface bao trọn thao tác đặt hàng, từ kiểm tra tồn kho đến lưu đơn. Mỗi cách tự quyết định transaction và câu lệnh SQL của mình.

Giá trị cấu hình không hợp lệ phải làm ứng dụng dừng ngay khi khởi động. Nếu lặng lẽ chạy cách mặc định, kết quả đo sẽ bị gán nhầm.

## 4. Dữ liệu

Giai đoạn 0–1 có ba bảng. Một đơn chỉ gồm một sản phẩm và số lượng.

```mermaid
erDiagram
    products ||--|| inventory : "có"
    products ||--o{ orders : "được đặt"

    products {
        bigint id PK
        text name
        numeric price
    }
    inventory {
        bigint product_id PK
        int initial_quantity "tồn ban đầu, dùng để đối chiếu"
        int available_quantity "tồn còn lại"
    }
    orders {
        uuid id PK
        bigint product_id FK
        int quantity
        numeric unit_price "giá lúc đặt"
        timestamptz created_at
    }
```

Chưa có người dùng, giới hạn mua, thanh toán và trạng thái đơn. Chúng được thêm ở kịch bản cần tới.

### Điều kiện luôn phải đúng

Sau mỗi lần chạy tải, dữ liệu phải thỏa cả ba điều kiện:

1. `available_quantity >= 0`
2. Tổng `quantity` đã đặt không vượt `initial_quantity`
3. `initial_quantity = available_quantity + tổng quantity đã đặt`

Sai bất kỳ điều kiện nào thì cách xử lý đó không đạt, dù nhanh đến đâu.

## 5. API giai đoạn 0–1

| Method và đường dẫn | Công dụng | Kết quả |
| --- | --- | --- |
| `POST /api/orders` | Đặt hàng | `201`, `400`, `404`, `409` |
| `GET /api/orders/{id}` | Xem đơn | `200`, `404` |
| `GET /api/products/{id}` | Xem sản phẩm và tồn kho | `200`, `404` |
| `GET /health` | Kiểm tra API và kết nối database | `200`, `503` |

Ví dụ đặt hàng:

```http
POST /api/orders
Content-Type: application/json

{ "productId": 1, "quantity": 1 }
```

Lỗi trả về theo chuẩn ProblemDetails, kèm trường `code` để k6 phân loại:

| HTTP | `code` | Ý nghĩa | Tính là lỗi khi đo? |
| --- | --- | --- | --- |
| 400 | `INVALID_REQUEST` | Dữ liệu gửi lên sai | Có |
| 404 | `PRODUCT_NOT_FOUND` | Không có sản phẩm | Có |
| 404 | `ORDER_NOT_FOUND` | Không có đơn | Có |
| 409 | `OUT_OF_STOCK` | Hết hàng | Không, đếm riêng |
| 5xx | | Lỗi hệ thống | Có |

## 6. Môi trường chạy

### Hai chế độ

| | Chế độ code | Chế độ đo |
| --- | --- | --- |
| API chạy ở | Windows, trong IDE | Container trong VM |
| Bản build | Debug | Release |
| PostgreSQL | Trong VM | Trong VM |
| Dùng để | Viết và debug | Lấy số liệu |

Không so số liệu giữa hai chế độ.

### Tài nguyên VM

VM hiện có **4 vCPU, RAM 4GB, ổ đĩa 20GB**. Mức này đủ cho giai đoạn 0 và 1, sau đó cần tăng dần:

| Trước khi bắt đầu | vCPU | RAM | Ổ đĩa | Lý do |
| --- | --- | --- | --- | --- |
| Giai đoạn 0 | 2 | 4GB | 20GB | Đủ để dựng khung |
| Giai đoạn 1 | 4 | 4GB | 20GB | API và PostgreSQL cần phần CPU riêng để đo |
| Giai đoạn 2 | 4 | 4GB | 60GB | Dữ liệu lớn, image và log. Tăng RAM nếu số đo cho thấy thiếu |
| Giai đoạn 3 | 4 | 8GB | 60GB | Thêm Redis, RabbitMQ, Worker |

Phân chia khi đo ở giai đoạn 1:

| Container | CPU | RAM |
| --- | --- | --- |
| Shop.Api | 1,5 | 1GB |
| PostgreSQL | 1,5 | 1GB |
| Phần còn lại của VM | 1 | khoảng 1,3GB |

Đây là điểm khởi đầu. Nếu đổi cấu hình, phải đo lại tất cả các cách đang so sánh.

### Mạng và cổng

VM chạy Ubuntu 26.04 LTS, dùng mạng NAT của VMware với IP cố định `192.168.78.10`. IP này nằm ngoài dải VMware tự cấp (`192.168.78.128–254`) và được đặt trong `/etc/netplan/99-lab-static.yaml`.

Docker CLI trên Windows trỏ vào VM qua context tên `lab`. Máy khác có thể dùng IP khác, khi đó tạo context theo IP của máy đó.

| Cổng trong VM | Dịch vụ | Ai dùng |
| --- | --- | --- |
| 22 | SSH | Docker CLI trên Windows |
| 8080 | Shop.Api | k6 |
| 5432 | PostgreSQL | API ở chế độ code, công cụ xem database |

Chỉ mở các cổng này cho máy Windows, không đưa ra Internet. Mật khẩu nằm trong file `.env` và không commit.

### Lưu ý khi điều khiển Docker từ xa

Khi Docker CLI trên Windows trỏ vào VM, đường dẫn bind mount được hiểu là **đường dẫn trong VM**, không phải trên Windows. Vì vậy file cấu hình trong `infra/` được đóng vào image khi build. Dữ liệu PostgreSQL dùng named volume.

Build cũng dùng CPU của VM, nên không build trong lúc đang đo.

## 7. Giới hạn của mô hình

- Windows và VM dùng chung một CPU vật lý. Số đo chỉ dùng để **so các cách với nhau**, không dùng để kết luận hệ thống phục vụ được bao nhiêu người dùng thật.
- i7-12700 có nhân P và nhân E với tốc độ khác nhau, nên kết quả có thể dao động giữa các lần chạy. Cách đo để giảm sai số nằm trong [plan_implement.md](plan_implement.md#quy-trình-đo).
- Giai đoạn 5 chạy nhiều instance trên cùng một VM. Nó mô phỏng được cân bằng tải và deploy, không mô phỏng được việc hỏng cả một máy chủ.

## 8. Quyết định kiến trúc

| Quyết định | Lý do | Xem lại khi |
| --- | --- | --- |
| .NET 8 | Dự án cá nhân, máy đã có runtime. Chấp nhận việc .NET 8 hết hỗ trợ từ 10/11/2026 vì lab chỉ chạy trong mạng nội bộ | Đưa lab ra Internet, hoặc thư viện cần dùng bỏ hỗ trợ .NET 8 |
| PostgreSQL | Nhẹ hơn SQL Server, hợp với VM ít RAM | Sau giai đoạn 1, nếu muốn so hành vi khóa với SQL Server |
| EF Core, kèm SQL thuần khi cần | Một công cụ đủ cho mọi kịch bản | Số đo cho thấy EF Core là nút thắt, khi đó thêm Dapper để so |
| Một ứng dụng chia module | Tập trung vào vấn đề tải và lỗi, không tốn sức vận hành nhiều service | Có kịch bản thật sự cần tách service |
| Docker CLI qua SSH | Một lệnh từ Windows, không cần chép code thủ công | Bind mount hoặc tốc độ build trở thành vấn đề |
