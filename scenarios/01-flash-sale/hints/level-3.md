# Mức 3: hướng giải, chưa có code

Mỗi hướng là một cách sửa riêng. Đọc hướng bạn đang làm, chưa cần đọc các hướng khác.

## Hướng 1: để database tự tính

1. Bỏ bước đọc tồn kho rồi tính trong API. Gửi **một câu `UPDATE`** để database tự trừ, và chỉ trừ khi còn đủ hàng.
2. Đọc số dòng câu đó đã sửa. Bằng 0 thì nghĩa là hết hàng hoặc không có sản phẩm: kiểm tra thêm để trả đúng `404` hay `409`.
3. Chỉ tạo đơn khi trừ được. Đặt câu `UPDATE` và việc thêm đơn **trong cùng một transaction**, để không có trường hợp trừ kho mà không có đơn.
4. Giá sản phẩm vẫn cần để ghi vào đơn: lấy ở đâu cho đúng?

Điểm cần tự kiểm chứng: cách này có cần transaction mức cao hơn mặc định không? Vì sao?

## Hướng 2: bắt người khác chờ

1. Mở transaction **trước** khi đọc.
2. Đọc dòng tồn kho bằng câu có **khóa dòng**, để request khác muốn đọc cùng dòng theo cách đó phải chờ.
3. Kiểm tra, trừ kho, thêm đơn, rồi commit. Khóa được nhả khi transaction kết thúc.
4. Giữ transaction ngắn nhất có thể. Đừng làm việc gì chậm trong lúc đang giữ khóa.

Điểm cần tự kiểm chứng: nếu khóa sau khi đã đọc xong thì có còn lỗi không? Thử với test đồng thời.

## Hướng 3: phát hiện khi bị chen

1. Đánh dấu một cột làm **concurrency token**. Có thể dùng `xmin` của PostgreSQL, hoặc thêm cột phiên bản bằng migration mới.
2. Khi lưu, EF Core tự thêm điều kiện "phiên bản vẫn như lúc đọc". Nếu bị chen, không dòng nào được sửa và EF Core báo `DbUpdateConcurrencyException`.
3. Bắt lỗi đó, **đọc lại dữ liệu mới** rồi thử lại, có giới hạn số lần. Hết lượt thử thì trả lỗi.
4. Lưu ý: khi thử lại, các thay đổi cũ vẫn còn trong `DbContext`. Cần dọn trước khi đọc lại.

Điểm cần tự kiểm chứng: vì sao hết lượt thử thì không nên trả `409 OUT_OF_STOCK`? Nên trả gì, và bài đo tính nó là gì?

## Cách thứ tư (tùy chọn)

Dùng isolation level `Serializable` cho bản Naive và thử lại khi PostgreSQL báo lỗi tuần tự hóa. So với ba hướng trên ở bài B.

## Khi đo

- Bài A: mỗi cách phải đúng cả ba điều kiện trong **mọi** lần chạy.
- Bài B: so throughput, p95 và số lỗi. Mở `docker stats` và `pg_stat_activity` để xem lúc chậm thì đang chờ gì.
- Ghi vào `decision.md`: cách nào tốt khi ít người tranh nhau, cách nào tốt khi rất nhiều người tranh một sản phẩm.
