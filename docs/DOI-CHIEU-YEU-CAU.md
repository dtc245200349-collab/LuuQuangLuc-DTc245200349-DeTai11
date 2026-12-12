# Đối chiếu yêu cầu đề tài 11

Sinh viên: Lưu Quang Lực — dtc245200349, CNTT K23E.

## Chức năng bắt buộc

| Yêu cầu | Mã nguồn / thao tác minh họa |
|---|---|
| Tạo chiến dịch | POST /campaigns; form Tạo chiến dịch |
| Nhập người nhận | Form nhập dòng, dấu phẩy/chấm phẩy hoặc tệp txt; chuẩn hóa và loại trùng |
| Tạo job qua RabbitMQ | POST /campaigns/{id}/start; transaction Outbox; OutboxPublisher |
| Nhiều Worker độc lập | Notification.Worker, Compose scale=2; WorkerId trong lịch sử |
| Kết quả từng thông báo | deliveries, delivery_attempts; trạng thái và lỗi |
| Pending/Sent/Failed | GET /campaigns/{id}; tổng hợp từ database |
| Chi tiết gửi | GET /campaigns/{id}/deliveries; API attempts và hộp thoại lịch sử |
| Chạy lại lỗi | RetryScheduler tự động hữu hạn; POST retry-failed thủ công |

## Kỹ thuật và phần mở rộng

C#/.NET 10, ASP.NET Core Minimal API; Web Client; PostgreSQL; RabbitMQ. API, Worker, Audit có Dockerfile riêng, chạy qua service name trong Compose. Biến môi trường và .env.example phục vụ triển khai; .env thật không nộp.

MEP chính: Queue-based để chia việc cho Worker. Request-response cho Web/API; lệnh gửi bất đồng bộ One-way về mặt nghiệp vụ; Publish-subscribe cho audit trên queue riêng. Polling giao diện là request-response, không gọi là streaming/push. Xem PHAN-TICH-VA-LUA-CHON-MEP.md.

Mở rộng hiện có: retry/backoff, DLQ, consumer giảm trùng bằng trạng thái/generation/lease, correlation ID, health endpoint, JSON logging, đăng nhập Admin, subscriber audit và outbox sự kiện. Không cam kết exactly-once với SMTP, HA hoặc throughput khi chưa đo.

## Kịch bản bảo vệ

1. Chạy Chay-NotifyLab.cmd, đăng nhập, mở cả NotifyLab và Mailpit.
2. Tạo bản nháp với địa chỉ thường, retry+ và fail+ trong chế độ Mailpit/demo.
3. Bắt đầu gửi; giải thích API nhận lệnh khác với email đã Sent.
4. Mở lịch sử: chỉ ra nhiều WorkerId và retry hữu hạn; đối chiếu thư trong Mailpit.
5. Gửi lại thư lỗi: bản ghi Sent không bị gửi lại.
6. Mở audit: sự kiện kết quả đi qua queue riêng, không chia job với Worker.
7. Minh họa phục hồi bằng bộ kiểm thử riêng; không dừng container SMTP thật khi đang có chiến dịch gửi.

## Hồ sơ nộp

README hướng dẫn triển khai; docs/BAO-CAO.md là bản báo cáo kỹ thuật; tài liệu MEP chứa sơ đồ kiến trúc và luồng; docs/KIEM-THU.md ghi bằng chứng và giới hạn. requests.http phục vụ gọi API thủ công. Ảnh cũ chỉ minh họa giao diện tại thời điểm chụp, không mặc nhiên chứng minh phiên bản hiện tại đã kiểm thử.
