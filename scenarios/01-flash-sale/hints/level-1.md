# Mức 1: câu hỏi dẫn dắt

Trả lời từng câu, viết ra giấy cũng được.

## Hiểu lỗi

1. Bản Naive **đọc** tồn kho, **tính** số mới trong API, rồi **ghi** xuống. Giữa lúc đọc và lúc ghi, điều gì có thể xảy ra mà API không biết?
2. A và B cùng đọc thấy tồn kho là 5, mỗi người mua 1. Mỗi người gửi xuống database con số nào? Cuối cùng kho còn bao nhiêu, có bao nhiêu đơn?
3. Mỗi request mất bao lâu, và bao lâu thì có một request mới? Hai con số đó nói gì về số lần hai request đụng nhau?

## Hướng 1: để database tự tính

4. Câu `UPDATE` hiện tại gửi xuống một con số đã tính sẵn. SQL có cho phép viết "lấy giá trị đang có trong cột, trừ đi 1" ngay trong câu `UPDATE` không?
5. Làm sao để câu đó **không trừ** khi kho không đủ? Điều kiện ấy đặt ở đâu trong câu SQL?
6. Sau khi chạy câu đó, API làm sao biết nó **có trừ được hay không**, để trả `201` hay `409`?

## Hướng 2: bắt người khác chờ

7. Có cách nào để khi A đang làm việc với dòng tồn kho, B phải **đứng chờ** đến khi A xong không?
8. B nên bắt đầu chờ từ bước nào: lúc đọc hay lúc ghi? Chờ sai bước thì còn lỗi không?
9. Khi nhiều người cùng chờ một dòng, tốc độ sẽ thế nào?

## Hướng 3: cứ làm, nhưng phát hiện khi bị chen

10. Lúc ghi, nếu API kiểm tra lại tồn kho trong database **có còn đúng là con số mình đã đọc không**, thì có nhận ra bị chen không?
11. Phát hiện bị chen rồi thì nên làm gì: báo lỗi hay thử lại? Thử lại bao nhiêu lần?

## Câu hỏi chung

12. Tạo đơn và trừ kho là **hai việc**. Nếu một việc xong mà việc kia hỏng thì sao? Hai việc cần đi cùng nhau thế nào?
13. Trong mỗi hướng, ai là người giữ trật tự: API hay database? Nếu sau này chạy **2 bản API** cùng lúc, hướng nào vẫn đúng?
