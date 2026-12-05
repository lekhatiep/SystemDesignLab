

# Quy tắc viết code

Mục tiêu là code dễ đọc, và các cách xử lý trong một kịch bản khác nhau đúng ở phần cần so sánh.

> Tài liệu cố ý không hướng dẫn cách xử lý transaction, khóa, retry hay cache. Đó là nội dung nghiên cứu. Sau mỗi kịch bản, có thể rút ra quy tắc mới và thêm vào [cuối tài liệu](#quy-tắc-rút-ra-từ-kịch-bản).

## 1. Nguyên tắc chung

1. **Đơn giản trước.** Không thêm interface, tầng hay thư viện khi chưa có nhu cầu thật.
2. **Chỉ tách code dùng chung khi đã lặp thật**, không tách vì đoán sẽ cần.
3. **Code có lỗi cố ý phải được ghi rõ.** Bản gốc của kịch bản có comment nêu tên kịch bản ở đầu class, không giải thích lỗi nằm ở đâu.
4. **Không sửa bản gốc sau khi đã đo.** Muốn thử cách khác thì viết class mới.
5. **Ưu tiên dễ đọc hơn ngắn gọn hay khéo léo.** Người khác phải hiểu và review được dễ dàng.
6. **Không tối ưu sớm.** Chỉ tối ưu khi có số đo.
7. **Chỉ làm đúng yêu cầu.** Không sửa code không liên quan, không viết lại code đang chạy tốt khi không có lý do rõ ràng.
8. **Không tự đoán nghiệp vụ.** Yêu cầu chưa rõ thì hỏi lại.
9. **Có nhiều cách thì chọn cách đơn giản nhất đáp ứng yêu cầu.** Riêng trong kịch bản, vẫn viết nhiều cách để so sánh.

## 2. Ngôn ngữ

| Nội dung | Ngôn ngữ |
| --- | --- |
| Tên class, hàm, biến, bảng, cột | Tiếng Anh |
| Log, mã lỗi | Tiếng Anh |
| Commit message | Tiếng Việt |
| Tài liệu trong `docs/` và `scenarios/` | Tiếng Việt |
| Comment | Tiếng Việt hoặc tiếng Anh, thống nhất trong một file |

Comment giải thích **vì sao**, như quy tắc nghiệp vụ hoặc quyết định khó thấy. Không lặp lại điều code đã nói.

## 3. C# và .NET

- Target `net8.0`, bật `Nullable`, `ImplicitUsings` và `TreatWarningsAsErrors`.
- Định dạng theo `.editorconfig`. Chạy `dotnet format` trước khi commit.
- Mỗi file một type chính, dùng file-scoped namespace.

| Loại | Kiểu đặt tên | Ví dụ |
| --- | --- | --- |
| Class, method, property | PascalCase | `PlaceOrderAsync` |
| Interface | Có `I` ở đầu | `IPlaceOrderStrategy` |
| Biến, tham số | camelCase | `productId` |
| Field private | `_camelCase` | `_dbContext` |
| Method bất đồng bộ | Có `Async` ở cuối | `GetOrderAsync` |
| Biến boolean | Đọc lên thành câu đúng/sai | `isValid`, `hasPermission`, `canProcess` |

Tên phải nói rõ mục đích. Tránh viết tắt khó hiểu.

Cú pháp dễ đọc (người review không cần tra cú pháp C# mới hiểu được code):

- Ưu tiên cú pháp tường minh hơn cú pháp rút gọn.
- Tránh `..`, `^` và pattern matching phức tạp khi chúng làm code khó đọc.
- Dùng vòng lặp và `if` thông thường khi logic dễ theo dõi hơn. Không dồn nhiều thao tác vào một câu LINQ dài.
- Không lồng nhiều toán tử ba ngôi `? :`.
- Chỉ dùng expression-bodied member (`=>`) khi nội dung hiểu được ngay.

Method:

- Mỗi method làm một việc rõ ràng, ngắn và ít tham số.
- Trả về sớm (early return) thay cho `if/else` lồng sâu.
- Tách logic phức tạp thành private method khi giúp dễ đọc hơn. Không tách thao tác một dòng đơn giản, không giấu nghiệp vụ sau quá nhiều method phụ.
- Không viết trực tiếp số hoặc chuỗi có ý nghĩa đặc biệt trong logic. Đặt tên bằng hằng số.

Bất đồng bộ:

- Dùng `async/await` xuyên suốt cho I/O. Không dùng `.Result`, `.Wait()` hay `async void`.
- Nhận và truyền tiếp `CancellationToken`.
- Không đánh dấu `async` khi method không có thao tác bất đồng bộ.

Kiểu dữ liệu:

- Tiền dùng `decimal`.
- Thời gian dùng `DateTimeOffset` theo UTC.
- Request và response dùng `record`. Không trả thẳng entity ra API.

## 4. Tổ chức module

- Code nghiệp vụ nằm trong `Modules/<Tên>/`, theo [cấu trúc code](architecture.md#3-cấu-trúc-code).
- Endpoint chỉ đọc request, gọi xử lý và đổi kết quả sang HTTP. Không viết nghiệp vụ trong endpoint.
- Dùng `DbContext` trực tiếp, không bọc thêm repository.
- Các cách xử lý nằm trong `Strategies/`, mỗi cách một class, tên có dạng `<Tên>PlaceOrderStrategy`.
- Các cách xử lý không gọi lẫn nhau và không dùng chung class cha. Đọc một file phải hiểu trọn một cách. Đây là ngoại lệ của việc tránh lặp logic nghiệp vụ.
- Dùng constructor injection và đăng ký dependency tại cấu hình DI chung. Riêng endpoint nhận dependency qua tham số của handler. Không dùng service locator.
- Chỉ phụ thuộc vào interface khi có ích, ví dụ khi có nhiều cách cài đặt.
- Không đổi interface hoặc API công khai khi không có lý do rõ ràng.

## 5. Database

- Tên bảng và cột dùng `snake_case`, ví dụ `available_quantity`.
- Đổi schema bằng EF Core migration, không sửa tay trong database.
- Không sửa migration đã commit. Tạo migration mới.
- Chỉ đổi schema khi yêu cầu nêu rõ.
- Tách thao tác database khỏi logic nghiệp vụ khi có thể. Các class trong `Strategies/` là ngoại lệ, vì cách truy cập dữ liệu chính là phần cần so sánh.
- Tránh truy vấn thừa và N+1. Dùng `AsNoTracking()` cho truy vấn chỉ đọc khi phù hợp. Bản gốc có lỗi cố ý của kịch bản được miễn quy tắc này.
- SQL thuần phải truyền giá trị bằng tham số. Không ghép chuỗi.

```csharp
// Đúng: EF Core đổi giá trị nội suy thành tham số
await db.Database.ExecuteSqlAsync(
    $"DELETE FROM orders WHERE product_id = {productId}", cancellationToken);

// Sai: ghép chuỗi, có nguy cơ SQL injection
await db.Database.ExecuteSqlRawAsync(
    "DELETE FROM orders WHERE product_id = " + productId, cancellationToken);
```

## 6. Lỗi và log

- Tình huống nghiệp vụ dự kiến được, như hết hàng, trả về bằng kiểu kết quả. Không ném exception.
- Exception dành cho lỗi ngoài dự kiến và được xử lý ở một chỗ chung. Không `catch` rồi bỏ qua.
- Chỉ dùng `try/catch` khi xử lý được lỗi hoặc bổ sung được thông tin có ích.
- Không trả chi tiết exception hay stack trace cho client.
- Kiểm tra mọi dữ liệu từ bên ngoài gửi vào.
- Lỗi API theo ProblemDetails và có `code`, theo [bảng mã lỗi](architecture.md#5-api-giai-đoạn-01).
- Log có cấu trúc, không nội suy chuỗi:

```csharp
_logger.LogWarning("Order rejected for product {ProductId}", productId);
```

- Không log mật khẩu, token, connection string hay dữ liệu nhạy cảm.
- Khi đo, đặt mức log là `Warning`, vì ghi log cho từng request làm sai lệch kết quả.

## 7. Cấu hình

- Giá trị thay đổi theo môi trường đọc từ cấu hình hoặc biến môi trường, không viết cứng.
- Kiểm tra cấu hình khi khởi động. Giá trị sai thì dừng ngay.
- Không viết cứng hay commit mật khẩu, API key. `.env.example` chỉ chứa tên biến và giá trị mẫu.
- Image Docker ghi rõ phiên bản, không dùng `latest`.

## 8. Test

| Loại | Công cụ | Dùng để |
| --- | --- | --- |
| Đúng sai | xUnit, PostgreSQL thật trong VM | Kiểm tra nghiệp vụ và dữ liệu |
| Tải | k6 | Tái hiện lỗi, đo hiệu năng |

- Viết unit test cho logic nghiệp vụ quan trọng, gồm trường hợp thường, trường hợp biên và trường hợp lỗi.
- Test độc lập với nhau và cho kết quả ổn định. Test đồng thời của bản gốc có thể không ổn định, vì lỗi phụ thuộc thời điểm.
- Không dùng EF Core InMemory, vì nó không có hành vi đồng thời của PostgreSQL.
- Test dùng database riêng, không dùng database đang đo.
- Tên test theo dạng `<Hành động>_<Điều kiện>_<Kết quả>`, ví dụ `PlaceOrder_WhenStockIsZero_ReturnsOutOfStock`.
- Cùng một bộ test chạy cho mọi cách xử lý. Bản gốc được phép trượt test đồng thời, và điều này phải được ghi rõ trong test. Test đồng thời gắn `[Trait("Category", "Concurrency")]` để lọc được.
- Không sửa hay nới lỏng test có sẵn chỉ để code mới được đạt.
- Chạy các test liên quan sau khi viết code. Không nói test đạt khi chưa chạy.

## 9. Script k6

- Địa chỉ API và mức tải nhận qua biến môi trường, không viết cứng.
- Đếm riêng: đặt thành công, hết hàng, lỗi.
- Không đổi script giữa các lần đo đang so sánh. Nếu đổi, đo lại tất cả.
- Chỉ bắn tải vào hệ thống của mình hoặc hệ thống được phép test.

## 10. Git

- `main` luôn build và chạy được.
- Mỗi giai đoạn một nhánh, tên `stage_<số>`, ví dụ `stage_1`, `stage_3a`, tạo từ `development`.
- Xong giai đoạn, chủ repo tự merge vào `development`.
- Claude phải hỏi trước mỗi lần commit và push.
- Commit nhỏ, một mục đích.
- Commit message theo dạng `dd/mm/yyyy/hhmmss Nội dung`, giờ 24h, tối đa 500 ký tự, ngắn gọn và dễ hiểu:

```text
16/11/2026/192112 Giai đoạn 0: tạo solution
```

- Commit code trước khi đo, để kết quả gắn với một commit cụ thể.

## 11. Trước khi commit

- [ ] Build không có cảnh báo
- [ ] Đã chạy `dotnet format`
- [ ] Test đạt, trừ các trường hợp trượt cố ý đã ghi rõ
- [ ] Không có mật khẩu trong thay đổi
- [ ] Tài liệu khớp với code
- [ ] Không có thay đổi ngoài yêu cầu hoặc phức tạp không cần thiết

## 12. Quy trình làm một thay đổi

Trước khi viết code:

1. Đọc cấu trúc dự án và code liên quan.
2. Hiểu yêu cầu nghiệp vụ.
3. Xác định các file cần đổi.
4. Với việc không đơn giản, nêu hướng làm trước.

Khi viết code, thay đổi nhỏ và tập trung, dùng lại code có sẵn khi phù hợp.

Khi báo cáo xong việc, trình bày ngắn gọn:

- **File thay đổi:** file đã sửa và file mới.
- **Cách làm:** logic chính và luồng nghiệp vụ.
- **Quyết định thiết kế:** các quyết định kỹ thuật quan trọng và lý do.
- **Test:** test đã chạy và kết quả.
- **Vấn đề còn lại:** giới hạn hoặc điểm cần lưu ý.

Báo cáo của Claude vẫn theo quy tắc không để lộ lời giải trong [CLAUDE.md](../CLAUDE.md).

## Quy tắc rút ra từ kịch bản

Chưa có. Mỗi quy tắc thêm vào đây phải dẫn tới `decision.md` hoặc `postmortem.md` làm căn cứ.
