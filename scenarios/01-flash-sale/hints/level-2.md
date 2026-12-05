# Mức 2: tên khái niệm cần đọc

Mỗi mục là một từ khóa để tìm đọc. Nên đọc tài liệu chính thức của PostgreSQL và EF Core.

## Hiểu lỗi

- **Race condition**: kết quả phụ thuộc vào thứ tự các request chen nhau.
- **Lost update**: một lần ghi đè mất thay đổi của lần ghi khác.
- **Read-modify-write**: mẫu "đọc, tính, ghi" gây ra lost update.

## Chung cho mọi hướng

- **Transaction** và **ACID**, nhất là tính *atomicity*.
- **Isolation level** trong PostgreSQL: `Read Committed` (mặc định), `Repeatable Read`, `Serializable`. Mức mặc định ngăn được gì, không ngăn được gì?
- EF Core: `SaveChanges` có tự mở transaction không? `Database.BeginTransactionAsync` dùng khi nào?

## Hướng 1: để database tự tính

- **Atomic update**, **conditional update**: câu `UPDATE ... SET cột = cột - ...` kèm điều kiện trong `WHERE`.
- **Rows affected**: số dòng một câu `UPDATE` đã sửa.
- EF Core: `ExecuteUpdateAsync`, hoặc `Database.ExecuteSqlAsync` (xem lưu ý về tham số trong [coding_rule.md](../../../docs/coding_rule.md#5-database)).

## Hướng 2: bắt người khác chờ

- **Pessimistic locking**, **row-level lock**.
- PostgreSQL: `SELECT ... FOR UPDATE`, và các biến thể `NOWAIT`, `SKIP LOCKED`.
- **Lock contention**: điều gì xảy ra khi nhiều request chờ cùng một dòng?
- EF Core: `FromSql` để viết câu `SELECT` riêng.

## Hướng 3: phát hiện khi bị chen

- **Optimistic concurrency control**, **compare-and-swap**.
- **Concurrency token**, **row version**. Trong PostgreSQL có cột hệ thống `xmin`.
- EF Core: `IsConcurrencyToken`, `DbUpdateConcurrencyException`. Với Npgsql, tìm "Npgsql EF Core concurrency token xmin".
- **Retry**: thử lại khi xung đột, và vì sao phải giới hạn số lần thử.

## Để so sánh các hướng

- **Contention** cao và thấp ảnh hưởng thế nào đến từng hướng?
- **Hot row**: một dòng bị rất nhiều request cùng sửa.
