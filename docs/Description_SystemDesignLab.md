# Kế hoạch System Design Lab

Dec 3, 2026 · @tiep

## Mô tả đề tài

Đề tài là một hệ thống bán hàng thu nhỏ, cố tình đặt vào tình huống tải cao và lỗi để nghiên cứu system design. Flash sale là kịch bản đầu tiên. Mục tiêu dài hạn là rèn năng lực senior backend.

- **Mục tiêu:** tái hiện lỗi, thử nhiều cách sửa, đo kết quả và ghi lại quyết định.
- **Trong phạm vi:** đồng thời cao, đồng bộ tồn kho, xử lý failure, database, cache, queue, quan sát hệ thống, mở rộng và triển khai.
- **Ngoài phạm vi giai đoạn đầu:** giao diện người dùng, microservices, cloud, thanh toán thật.
- **Sản phẩm:** một repo chạy được trên máy cá nhân, kịch bản tải, và ghi chép quyết định cho từng kịch bản.

**Nguyên tắc nghiên cứu:** người dùng tự giải quyết các vấn đề nghiên cứu: tự phân tích, tự tìm cách sửa và tự ghi quyết định. Claude chỉ gợi ý khi người dùng bí và yêu cầu, không đưa sẵn lời giải.

## Công nghệ và kiến trúc

Code của dự án là Shop.Api, Shop.Worker và Payment.Mock, còn lại dùng công cụ có sẵn.

| Thành phần | Công nghệ đề xuất | Thêm ở giai đoạn |
| --- | --- | --- |
| API | ASP.NET Core Web API (.NET 8), EF Core | 0 |
| Database | PostgreSQL | 0 |
| Chạy hạ tầng | Docker Engine và Compose trong Ubuntu Server VM (VMware) | 0 |
| Tạo tải | [k6](https://grafana.com/docs/k6/), chạy trên Windows | 1 |
| Quan sát | OpenTelemetry, Aspire Dashboard | 2 |
| Cache và queue | Redis, RabbitMQ, Worker service | 3 |
| Gây lỗi và chống lỗi | Toxiproxy, [Polly](https://devblogs.microsoft.com/dotnet/resilience-and-chaos-engineering/) (có sẵn chaos từ 8.3.0) | 4 |
| Mở rộng | Nginx, nhiều instance API | 5 |

Sơ đồ kiến trúc theo giai đoạn: xem [architecture.md](architecture.md#2-kiến-trúc-theo-giai-đoạn).

Trước giai đoạn 4, API kết nối thẳng tới database, cache và queue, chưa qua Toxiproxy.

**Môi trường:** máy i7-12700, RAM 16GB. k6, IDE và Claude CLI chạy trên Windows. API và hạ tầng chạy trong Ubuntu Server VM, hiện có 2 vCPU, 4GB RAM, 20GB ổ đĩa và [tăng dần theo giai đoạn](architecture.md#tài-nguyên-vm) đến 6–8 vCPU, 8GB RAM, 60GB ổ đĩa. Nếu Windows bật Hyper-V, WSL2 hoặc VBS thì VMware [chạy chậm hơn](https://knowledge.broadcom.com/external/article/389469/virtualized-intel-vtxept-not-supported-o.html).

## Cấu trúc dự án

Một repo dùng chung một domain bán hàng, mỗi kịch bản có thư mục riêng. Thư mục và service chỉ được thêm khi cần.

```text
system-design-lab/
├── docker-compose.yml        # dùng profiles để bật theo nhu cầu
├── src/
│   ├── Shop.Api/
│   │   └── Modules/          # Inventory, Orders, Catalog...
│   ├── Shop.Worker/          # giai đoạn 3
│   └── Payment.Mock/         # giai đoạn 4
├── tests/Shop.Tests/         # kiểm tra đúng sai
├── scenarios/
│   ├── 01-flash-sale/
│   │   ├── load.js           # kịch bản k6
│   │   ├── README.md         # đề bài, cách chạy, kết quả
│   │   └── decision.md       # chọn cách nào, vì sao
│   ├── 02-slow-query/
│   └── 03-duplicate-order/
├── infra/                    # cấu hình Toxiproxy, Nginx, OTel
└── README.md                 # mục lục kịch bản
```

Cách trừ kho được chọn bằng config, ví dụ `Strategy=Naive|Atomic|Optimistic|Pessimistic`, để cùng một bài test so được mọi cách.

Bài toán khác hẳn domain bán hàng thì thêm service riêng trong `src/`, vẫn dùng chung hạ tầng. Chỉ tách thư viện dùng chung khi các kịch bản thật sự lặp code.

## Hướng triển khai

Mỗi kịch bản đi theo cùng một vòng 5 bước.

1. **Dự đoán** hệ thống sẽ hỏng ở đâu.
2. **Tái hiện** bằng k6 và lưu bằng chứng.
3. **Sửa** bằng ít nhất 2 cách.
4. **Đo** tỷ lệ lỗi, latency p95, throughput.
5. **Ghi quyết định:** chọn gì, đánh đổi gì, khi nào nên đổi.

Phân chia công việc:

| Claude dựng | Bạn tự làm |
| --- | --- |
| Docker Compose, khung API, script k6 | Tự tìm và viết cách sửa cho mọi kịch bản |
| Bản Naive có lỗi bán lố | Chạy test, phân tích, ghi quyết định |
| Test kiểm tra đúng sai; gợi ý khi bạn bí; review code khi bạn yêu cầu | Viết postmortem sau mỗi lần làm sập lab |

Số đo trên một máy chỉ dùng để so các cách làm với nhau, với cùng cấu hình và dữ liệu.

## Các giai đoạn

Chỉ sang giai đoạn sau khi đạt tiêu chí hoàn thành của giai đoạn trước.

| Giai đoạn | Nội dung | Hoàn thành khi |
| --- | --- | --- |
| 0. Khung dự án | Ubuntu VM, Docker, k6, repo, API, database, dữ liệu mẫu | Một lệnh chạy được toàn bộ, gọi API đặt hàng thành công |
| 1. Concurrency | Flash sale: Naive, Atomic, Optimistic, Pessimistic | Naive bán lố được tái hiện; 3 cách sửa không bán lố; có bảng so sánh |
| 2. Database và quan sát | Dữ liệu lớn, index, N+1, connection pool, deadlock, trace và metric | Chỉ ra được nút thắt từ số liệu và đo lại sau khi sửa |
| 3. Cache và bất đồng bộ | Idempotency key, outbox, dead-letter queue, cache stampede, Redis Lua, xếp hàng qua queue | Retry không tạo đơn trùng; tắt RabbitMQ không mất đơn |
| 4. Failure | Payment chậm hoặc chết, timeout, retry, circuit breaker, saga, rate limit | Lỗi payment không làm sập API; tồn kho được hoàn đúng |
| 5. Mở rộng và triển khai | Nhiều instance, distributed lock, graceful shutdown, deploy và đổi schema khi có tải | Deploy giữa lúc chạy k6 mà không có request lỗi |

## Khả năng mở rộng

Sau giai đoạn 5, chọn hướng theo nhu cầu công việc hoặc phỏng vấn.

| Hướng | Thử nghiệm | Công cụ |
| --- | --- | --- |
| Bảo mật | Chống dò mật khẩu, thu hồi token, lỗi phân quyền, SQL injection | k6, OWASP ZAP |
| Độ bền | Chạy tải nhiều giờ, memory leak, thread pool starvation | dotnet-counters, dotnet-dump |
| Khôi phục sự cố | Backup, restore, đo RTO và RPO | pg\_dump, WAL archiving |
| Dữ liệu lớn | Read replica, replication lag, partitioning | PostgreSQL |
| Cloud | Autoscaling, multi-region, chi phí | Kubernetes hoặc cloud |
| Giao diện | Chọn kịch bản, xem kết quả | Angular |

## Rủi ro và quyết định

Rủi ro lớn nhất là lab phình to trước khi có kịch bản nào làm xong.

| Rủi ro | Cách giảm |
| --- | --- |
| Thêm quá nhiều công cụ cùng lúc | Chỉ thêm khi giai đoạn cần |
| Máy không đủ tài nguyên, k6 tranh CPU với API | Chạy app trong VM, giới hạn tài nguyên, giữ cấu hình giống nhau giữa các lần đo |
| Lab không thay được kinh nghiệm production | Tập postmortem, migrate khi đang có tải, review thiết kế |
| Bắn tải nhầm vào hệ thống của người khác | Chỉ test hệ thống của bạn hoặc được phép |

Đã chốt:

- **Môi trường:** VMware với Ubuntu Server VM; Docker sẽ cài ở giai đoạn 0.
- **Database:** PostgreSQL. Sau giai đoạn 1 có thể chạy lại flash sale trên SQL Server để so hành vi khóa.
- **Tạo tải:** k6.
- **Tiến độ:** đi theo tiêu chí hoàn thành, không đặt lịch theo số giờ.

Cách làm: bạn tự tìm cách sửa, chỉ xin gợi ý khi bí.
