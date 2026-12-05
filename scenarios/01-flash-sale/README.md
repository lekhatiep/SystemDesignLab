# 01. Flash sale

## Đề bài

Cửa hàng mở bán 100 sản phẩm giá rẻ. Rất nhiều người bấm đặt hàng cùng một lúc. Sau đợt bán, số đơn và tồn kho không khớp nhau.

Nhiệm vụ:

1. Dự đoán bản gốc [NaivePlaceOrderStrategy](../../src/Shop.Api/Modules/Orders/Strategies/NaivePlaceOrderStrategy.cs) hỏng thế nào.
2. Tái hiện lỗi và lưu bằng chứng.
3. Viết **3 cách sửa**, mỗi cách một class.
4. Đo cả 4 bản với cùng cấu hình.
5. Chọn một cách và ghi lý do vào [decision.md](decision.md).

Cách sửa đạt khi [ba điều kiện dữ liệu](../../docs/architecture.md#điều-kiện-luôn-phải-đúng) đúng trong **mọi** lần chạy.

## Bước 1. Dự đoán

Viết trước khi chạy tải và không sửa lại sau khi thấy kết quả.

Với kho 100 sản phẩm, 500 request/giây trong 30 giây:

- Số đơn được tạo: khoảng 500 đơn
- Tồn kho còn lại: -400
- Điều kiện dữ liệu nào sẽ sai: Số lượng đã đặt không vượt quá 100
- Vì sao: 500 request đầu tiên kiểm tra đều phát hiện tồn tại sản phẩm có số lượng đạt điều kiện, nhưng chỉ có 100 đơn là đúng, còn lại bị tạo đơn nhưng số lượng thực sự đã hết nên có 400 đơn bị sai.
Nghĩ lại:
- Số đơn được tạo: khoảng hơn 100 đơn
- Tồn kho còn lại: âm vài đơn
- Điều kiện dữ liệu nào sẽ sai: Số lượng đã đặt không vượt quá 100
- Vì sao: vì ở mỗi request sẽ có request xử lý chậm, nên đoạn code kiểm tra tồn kho vẫn chưa cập nhật, dẫn đến điều kiện diễn ra ở API sai, dẫn tới tạo thêm đơn hàng.


## Bước 2. Tái hiện

Hệ thống phải đang chạy (`docker compose up --build -d`). Từ thư mục gốc của repo:

```powershell
.\scenarios\01-flash-sale\run.ps1 -Stock 100 -Rate 500 -DurationSeconds 30
```

Lệnh này **xóa mọi đơn hàng**, chạy tải nhẹ 30 giây để làm nóng, reset kho, bắn tải, kiểm tra dữ liệu và lưu kết quả vào `results/`.

Nếu IP máy ảo khác `192.168.78.10`, thêm `-ApiUrl http://<IP>:8080`.

| Trường | Ý nghĩa |
| --- | --- |
| `requestsPerSecond` | Số request/giây đã gửi xong |
| `created`, `outOfStock`, `failed` | Đặt thành công, hết hàng, lỗi (gồm cả quá 10 giây không trả lời) |
| `droppedIterations` | Số request k6 không gửi kịp vì các request trước chưa xong |
| `latencyP95Ms` | 95% request nhanh hơn mức này |
| `orderCount`, `orderedQuantity` | Số đơn và tổng số lượng trong database |
| `stockNotNegative`, `notOversold`, `stockMatchesOrders` | Ba điều kiện dữ liệu |

So kết quả với dự đoán và ghi lại:

- Chỗ đoán đúng: tạo nhiều hơn 100 đơn
- Chỗ đoán sai, vì sao: tồn kho bị âm, vì tôi nghĩ 2  request trùng nhau trên api khi cập nhật lại stock sẽ có số âm
- Vì sao thực tế kho là 0 mà có 102 đơn:
Tại thời điểm kho còn 1, có 3 request cùng đọc được kết quả là 1, khi đến đoạn tạo đơn sẽ có 2 đơn bị sai
## Bước 3. Sửa

Mỗi cách sửa làm theo các bước sau:

1. Tạo class `<Tên>PlaceOrderStrategy` trong `src/Shop.Api/Modules/Orders/Strategies/`, cài interface `IPlaceOrderStrategy`.
2. Thêm một `case "<Tên>"` trong [OrdersModule.cs](../../src/Shop.Api/Modules/Orders/OrdersModule.cs).
3. Kiểm tra nhanh trên Windows:

   ```powershell
   $env:Orders__Strategy = "<Tên>"
   dotnet test
   Remove-Item Env:Orders__Strategy
   ```

   Mọi test phải đạt, kể cả test đồng thời. Test này gửi ít request, nên đạt ở đây chưa đủ để kết luận cách sửa đúng.

4. Sửa `ORDERS_STRATEGY=<Tên>` trong `.env`, rồi đóng gói lại:

   ```powershell
   docker compose up --build -d
   ```

Không sửa bản gốc. Nếu cần đổi bảng, tạo migration mới và đo lại cả bản gốc.

## Bước 4. Đo

Commit code trước khi đo, để mỗi kết quả gắn với một commit. Theo [quy trình đo](../../docs/plan_implement.md#quy-trình-đo), mỗi dòng dưới đây chạy ít nhất 3 lần cho từng cách, rồi lấy trung vị.

```powershell
# Bài A: đúng sai
.\scenarios\01-flash-sale\run.ps1 -Stock 100 -Rate 500 -DurationSeconds 30

# Bài B: hiệu năng
.\scenarios\01-flash-sale\run.ps1 -Stock 1000000 -Rate 500 -DurationSeconds 60
.\scenarios\01-flash-sale\run.ps1 -Stock 1000000 -Rate 1000 -DurationSeconds 60
.\scenarios\01-flash-sale\run.ps1 -Stock 1000000 -Rate 2000 -DurationSeconds 60
```

Trong lúc đo, mở cửa sổ khác để quan sát:

```powershell
# CPU và RAM của từng container
docker stats

# Các kết nối đang làm gì hoặc đang chờ gì
docker compose exec postgres psql -c "SELECT state, wait_event_type, wait_event, count(*) FROM pg_stat_activity WHERE datname = current_database() GROUP BY 1, 2, 3 ORDER BY 4 DESC"
```

Sau khi đo, xem câu SQL nào tốn thời gian nhất (số liệu được xóa mỗi lần reset):

```powershell
docker compose exec postgres psql -c "SELECT calls, round(mean_exec_time::numeric, 2) AS mean_ms, round(total_exec_time::numeric) AS total_ms, left(query, 80) AS query FROM pg_stat_statements ORDER BY total_exec_time DESC LIMIT 5"
```

### Kết quả bài A

| Cách | Số lần chạy | Số lần đúng cả ba điều kiện | Số đơn | Tồn kho còn |
| --- | --- | --- | --- | --- |
| Naive | | | | |

### Kết quả bài B

Ghi trung vị của các lần chạy.

| Cách | Tải (request/giây) | Throughput | p95 (ms) | Lỗi | Dropped |
| --- | --- | --- | --- | --- | --- |
| Naive | 500 | | | | |
| Naive | 1.000 | | | | |
| Naive | 2.000 | | | | |

## Khi bí

Hỏi Claude và nói rõ mức gợi ý: **mức 1** (câu hỏi dẫn dắt), **mức 2** (tên khái niệm cần đọc) hoặc **mức 3** (hướng giải, chưa có code).
