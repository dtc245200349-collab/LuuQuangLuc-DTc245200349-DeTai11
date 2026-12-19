# NotifyLab · Tuần 1 — Phân tích và chọn MEP

Lưu Quang Lực · dtc245200349 · CNTT K23E

## Bài toán
Phòng đào tạo gửi lịch thi tới nhiều sinh viên. Quản trị viên nhập tên chiến dịch, tiêu đề, nội dung và danh sách email. Người nhận chỉ thấy thư của mình. Người vận hành cần biết địa chỉ nào lỗi để gửi lại có chọn lọc.

## Kiến trúc đích
```mermaid
flowchart LR
 C[Admin Client] -->|REST và GraphQL| A[Campaign API]
 A -->|SignalR| C
 A -->|gRPC| V[Kiểm tra nội dung]
 A --> D[(PostgreSQL)]
 A --> Q[RabbitMQ]
 Q --> W1[Worker 1]
 Q --> W2[Worker 2]
 W1 --> D
 W2 --> D
 W1 --> M[Mailpit]
 W2 --> M
```
## Bản đồ 5 MEP
| Mẫu | Áp dụng | Lý do |
|---|---|---|
| Yêu cầu–phản hồi | Tạo, tra cứu, kiểm tra nội dung | Cần kết quả ngay |
| Một chiều | Lệnh gửi cho một người | API không đợi SMTP hoàn tất |
| Qua hàng đợi | Job cho từng địa chỉ | Chia tải, giữ việc khi worker dừng |
| Phát hành–đăng ký | Dự kiến tuần 7 cho audit và thống kê | Mỗi bên cần một bản sự kiện riêng |
| Truyền luồng/đẩy | SignalR theo mã chiến dịch | Client nhận tiến độ khi số liệu đổi |

## Mô hình và tiêu chí nghiệm thu
Campaign 1–N Delivery. Mỗi Delivery có mã riêng, email duy nhất trong chiến dịch, trạng thái Pending/Sent/Failed, số lần thử, worker và lỗi. Job mang mã Delivery. Tổng ba trạng thái bằng số địa chỉ sau loại trùng.

1. POST /campaigns tạo bản nháp. GET /campaigns và GET /campaigns/{id} trả danh sách và thống kê.
2. POST /campaigns/{id}/start chỉ khởi động một lần. API trả 202. Từ tuần 6 RabbitMQ phân việc cho hai worker độc lập.
3. GET /campaigns/{id}/deliveries cho biết từng kết quả. POST /campaigns/{id}/retry-failed chỉ chạy lại lỗi.
4. Thử hai địa chỉ hợp lệ, một địa chỉ trùng và một lỗi mô phỏng. Kiểm tra tổng 3, gửi lại đúng một địa chỉ.
5. Dừng worker, tạo chiến dịch rồi bật lại. Kiểm tra việc tồn được xử lý. Nếu SMTP đã nhận thư nhưng worker chưa lưu kết quả thì có rủi ro gửi lặp.

## Mốc phát triển
- Tuần 2 — REST API và PostgreSQL
- Tuần 3 — Cập nhật tiến độ qua SignalR
- Tuần 4 — Truy vấn GraphQL
- Tuần 5 — Kiểm tra nội dung qua gRPC
- Tuần 6 — RabbitMQ và hai worker gửi email
