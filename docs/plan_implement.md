# Kế hoạch triển khai

Tài liệu này cho biết dự án đang ở đâu, việc tiếp theo là gì và khi nào một giai đoạn được coi là xong.

- Mục tiêu và phạm vi của lab: [Description_SystemDesignLab.md](Description_SystemDesignLab.md)
- Thiết kế hệ thống: [architecture.md](architecture.md)
- Quy tắc viết code: [coding_rule.md](coding_rule.md)

## Tiến độ

**Hiện tại: giai đoạn 1, pha học. Việc tiếp theo là Bước 3 trong [kịch bản 01](../scenarios/01-flash-sale/README.md): viết các cách sửa.** Thông tin VM nằm trong [architecture.md](architecture.md#mạng-và-cổng).

| Giai đoạn | Nội dung | Trạng thái |
| --- | --- | --- |
| 0 | Khung dự án | Xong |
| 1 | Đồng thời cao: flash sale | Đang học |
| 2 | Database và quan sát | Chưa bắt đầu |
| 3a | Xử lý bất đồng bộ | Chưa bắt đầu |
| 3b | Cache | Chưa bắt đầu |
| 4 | Chịu lỗi | Chưa bắt đầu |
| 5 | Mở rộng và triển khai | Chưa bắt đầu |

Mỗi giai đoạn đi qua các trạng thái `Chưa bắt đầu` → `Đang dựng` → `Đang học` → `Xong`:

- **Đang dựng:** Claude dựng mọi thứ của giai đoạn: code lỗi, script đo, test, đề bài, file gợi ý 3 mức. Xong khi người học chạy thử được một vòng đầy đủ.
- **Đang học:** người học tự làm, Claude chỉ gợi ý và review, không sửa code.

Chỉ đổi trạng thái khi người học nói rõ. Nên dùng một phiên Claude riêng cho mỗi pha.

Chỉ sang giai đoạn sau khi giai đoạn trước đạt mọi tiêu chí hoàn thành. Không đặt lịch theo số giờ.

Giai đoạn 0 và 1 là bản thử. Xong giai đoạn 1, nhìn lại cách học rồi mới thêm công nghệ.

## Cách làm việc

### Ai làm gì

| Claude | Người học |
| --- | --- |
| Docker Compose, khung API, script k6 | Dự đoán, phân tích nguyên nhân |
| Bản gốc có lỗi của mỗi kịch bản | Tìm và viết các cách sửa |
| Test kiểm tra đúng sai | Chạy đo, so sánh, ghi quyết định |
| Gợi ý và review khi được yêu cầu | Viết postmortem |

### Ba mức gợi ý

Claude chỉ gợi ý khi được hỏi, và chỉ đến mức được yêu cầu. Nếu không nói rõ mức, bắt đầu từ mức 1.

1. **Câu hỏi dẫn dắt**, để người học tự nhìn ra vấn đề.
2. **Tên khái niệm** cần đọc thêm.
3. **Hướng giải**, chưa có code.

### Vòng 5 bước của mỗi kịch bản

| Bước | Việc làm | Ghi vào |
| --- | --- | --- |
| 1. Dự đoán | Viết ra hệ thống sẽ hỏng ở đâu, vì sao, trước khi chạy | `README.md` |
| 2. Tái hiện | Chạy k6, lưu bằng chứng lỗi | `results/` |
| 3. Sửa | Ít nhất 2 cách | `src/` |
| 4. Đo | Đo mọi cách với cùng cấu hình | `results/` |
| 5. Quyết định | Chọn gì, đánh đổi gì, khi nào nên đổi | `decision.md` |

Nếu hệ thống sập ngoài dự kiến, viết thêm `postmortem.md`: chuyện gì xảy ra, vì sao, phát hiện thế nào, lần sau tránh ra sao.

```text
scenarios/01-flash-sale/
├── README.md        # đề bài, dự đoán, cách chạy
├── load.js          # kịch bản k6
├── results/         # số đo từng lần chạy
├── decision.md
└── postmortem.md    # khi có sự cố
```

## Quy trình đo

Áp dụng cho mọi kịch bản, để kết quả so được với nhau.

1. Chạy API trong VM bằng bản Release, đúng giới hạn CPU và RAM trong [architecture.md](architecture.md#6-môi-trường-chạy).
2. Đóng các ứng dụng nặng trên Windows và không build trong lúc đo.
3. Chạy tải nhẹ 30 giây để làm nóng, rồi đưa dữ liệu về trạng thái ban đầu.
4. Đo mỗi cách **ít nhất 3 lần**, reset dữ liệu trước mỗi lần, lấy trung vị.
5. Kiểm tra [ba điều kiện dữ liệu](architecture.md#điều-kiện-luôn-phải-đúng) sau mỗi lần chạy.

**Bỏ lần đo** nếu CPU của Windows vượt khoảng 80%, hoặc k6 báo `dropped_iterations` mà API chưa chạm trần. Khi đó máy tạo tải có thể là nút thắt.

Mỗi kết quả ghi: ngày, commit, cách xử lý, cấu hình VM và container, tham số tải, throughput, latency p95, tỷ lệ lỗi, số lần hết hàng, kết quả kiểm tra dữ liệu.

## Giai đoạn 0: Khung dự án

**Mục tiêu:** từ Windows, một lệnh chạy được API và database trong VM.

Chuẩn bị môi trường:

- [x] Ghi lại phiên bản Ubuntu, địa chỉ IP của VM và đặt IP cố định
- [x] SSH từ Windows vào VM bằng key
- [x] Cài Docker Engine và Compose trong VM
- [x] Cài Docker CLI, plugin Compose và Buildx trên Windows (không cài Docker Desktop)
- [x] Tạo Docker context trỏ vào VM; `docker ps` từ Windows chạy được
- [x] Cài k6 trên Windows

Windows đã có .NET 8 runtime và SDK 9. SDK 9 build được project `net8.0`, nên không bắt buộc cài thêm SDK 8.

Dựng dự án:

- [x] Khởi tạo git, `.gitignore`, `.editorconfig`, `.env.example`
- [x] Tạo solution, `Shop.Api` và `Shop.Tests`
- [x] Tạo bảng và migration; migration chạy bằng container riêng trước khi API khởi động
- [x] Viết các endpoint trong [architecture.md](architecture.md#5-api-giai-đoạn-01)
- [x] Viết `IPlaceOrderStrategy`, bản Naive và phần chọn cách xử lý bằng cấu hình
- [x] Viết Dockerfile và `docker-compose.yml` có giới hạn tài nguyên
- [x] Viết lệnh tạo và reset dữ liệu mẫu
- [x] Viết test cho luồng đặt hàng tuần tự
- [x] Viết `README.md` ở thư mục gốc: cách cài và chạy

**Hoàn thành khi:**

- [x] `docker compose up --build` từ Windows chạy được toàn bộ
- [x] Đặt hàng thành công từ Windows và đơn có trong database
- [x] Đặt quá tồn kho, gửi tuần tự, nhận `409 OUT_OF_STOCK`
- [x] Xóa sạch container và volume rồi chạy lại vẫn được
- [x] Mọi test đạt

## Giai đoạn 1: Flash sale

**Vấn đề:** 100 sản phẩm được mở bán và rất nhiều người đặt cùng lúc. Sau đợt bán, số đơn và tồn kho không khớp nhau.

**Cấu hình VM:** 4 vCPU, RAM 4GB.

Có hai bài đo, vì 100 sản phẩm có thể hết trong chưa đầy một giây và phần còn lại chỉ đo được tốc độ trả lời "hết hàng".

| Bài đo | Tồn kho | Tải | Trả lời câu hỏi |
| --- | --- | --- | --- |
| A. Đúng sai | 100 | 500 request/giây trong 30 giây | Có bán lố hoặc lệch kho không? |
| B. Hiệu năng | 1.000.000 | 500, 1.000, 2.000 request/giây, mỗi mức 60 giây | Cách nào nhanh hơn, nghẽn ở mức nào? |

Cả hai dùng `constant-arrival-rate` của k6: tốc độ gửi không giảm khi API chậm. Mỗi request mua 1 sản phẩm. Các mức tải là điểm khởi đầu, chỉnh lại sau lần chạy đầu.

Việc cần làm:

- [x] Viết `load.js` cho bài A và B, cùng lệnh kiểm tra dữ liệu
- [ ] Viết dự đoán trước khi chạy
- [ ] Tái hiện bán lố với bản Naive, lưu bằng chứng
- [ ] Viết 3 cách sửa
- [ ] Chạy bài A và B cho mọi cách
- [ ] Lập bảng so sánh, viết `decision.md`

Giai đoạn này chưa có OpenTelemetry. Để giải thích kết quả, dùng `docker stats`, `pg_stat_activity` và `pg_stat_statements`.

**Hoàn thành khi:**

- [ ] Tái hiện được bán lố với bản Naive
- [ ] 3 cách sửa đều thỏa ba điều kiện dữ liệu trong mọi lần chạy
- [ ] Có bảng so sánh throughput, p95 và tỷ lệ lỗi
- [ ] `decision.md` trả lời được: chọn cách nào, vì sao, khi nào lựa chọn đó không còn đúng

## Giai đoạn 2–5

Các giai đoạn này chỉ ghi vấn đề và tiêu chí hoàn thành. Danh sách việc chi tiết được viết khi giai đoạn trước gần xong, dựa trên những gì đã học.

### Giai đoạn 2: Database và quan sát

**Vấn đề:** API chậm dần khi dữ liệu lớn lên, có lúc request treo hoặc lỗi dù CPU chưa cao.

**Trước khi bắt đầu:** tăng ổ đĩa VM lên 60GB.

**Hoàn thành khi:**

- [ ] Xem được trace của một request, từ API đến database
- [ ] Chỉ ra nút thắt bằng số liệu, không bằng phỏng đoán
- [ ] Có số đo trước và sau khi sửa, với cùng dữ liệu

### Giai đoạn 3a: Xử lý bất đồng bộ

**Vấn đề:** người dùng bấm đặt hàng hai lần thì có hai đơn. Queue ngừng hoạt động thì đơn bị mất.

**Trước khi bắt đầu:** tăng RAM của VM lên 8GB.

Khi đơn được xử lý sau, thời gian trả lời HTTP không còn so được với các cách ở giai đoạn 1. Phải đo thêm thời gian từ lúc gửi đến khi đơn có kết quả cuối.

**Hoàn thành khi:**

- [ ] Gửi lại cùng một yêu cầu không tạo đơn trùng
- [ ] Tắt RabbitMQ giữa lúc có tải, bật lại, không mất đơn
- [ ] Message xử lý lỗi nhiều lần được giữ lại để kiểm tra và không chặn message khác

### Giai đoạn 3b: Cache

**Vấn đề:** cache giúp API nhanh hơn, nhưng đôi lúc trả dữ liệu cũ, và khi cache hết hạn thì database bị dồn tải.

**Hoàn thành khi:**

- [ ] Có số đo trước và sau khi dùng cache
- [ ] Cache hết hạn giữa lúc tải cao không làm database quá tải
- [ ] Ghi rõ dữ liệu được phép cũ bao lâu và vì sao

### Giai đoạn 4: Chịu lỗi

**Vấn đề:** dịch vụ thanh toán chậm hoặc chết, kéo theo cả API. Một số đơn thanh toán thất bại nhưng hàng vẫn bị giữ.

**Hoàn thành khi:**

- [ ] Payment chậm hoặc chết không làm sập API
- [ ] Đơn thất bại thì tồn kho được hoàn đúng
- [ ] Có postmortem cho ít nhất một lần làm sập lab

### Giai đoạn 5: Mở rộng và triển khai

**Vấn đề:** chạy nhiều bản API làm lộ ra lỗi không có khi chạy một bản, và mỗi lần deploy lại có request bị lỗi.

**Hoàn thành khi:**

- [ ] Chạy ít nhất 2 bản API mà dữ liệu vẫn đúng
- [ ] Deploy bản mới giữa lúc chạy k6 mà không có request lỗi
- [ ] Đổi schema database khi có tải mà không có request lỗi

## Cập nhật tài liệu này

- Đánh dấu việc xong trong cùng commit với việc đó.
- Đổi trạng thái giai đoạn khi mọi tiêu chí hoàn thành đã đạt.
- Nếu đổi phạm vi hoặc tiêu chí, ghi lý do trong commit và sửa [Description_SystemDesignLab.md](Description_SystemDesignLab.md) nếu bị ảnh hưởng.

## Việc chờ pha dựng

Lỗi công cụ không gấp phát hiện trong pha học. Xử lý ở lần dựng tiếp theo.

Chưa có.
