# NotifyLab · Đề tài 11 · Hệ thống gửi thông báo hàng loạt

Lưu Quang Lực · dtc245200349 · CNTT K23E

| Mốc | Phần mới | Cách kiểm tra |
|---|---|---|
| [Tuần 1](Tuan1/README.md) | Phân tích, sơ đồ kiến trúc, 5 MEP | Đọc luồng và tiêu chí nghiệm thu |
| [Tuần 2](Tuan2/README.md) | REST và PostgreSQL | 4 địa chỉ đầu vào còn 3, thử gửi lại |
| [Tuần 3](Tuan3/README.md) | SignalR | Quan sát Progress theo mã chiến dịch |
| [Tuần 4](Tuan4/README.md) | GraphQL | So sánh hai tập trường và truy vấn sai |
| [Tuần 5](Tuan5/README.md) | gRPC | Thử tiêu đề 151 ký tự |
| [Tuần 6](Tuan6/README.md) | RabbitMQ, hai worker, Mailpit | Xem thư, worker và kết quả từng địa chỉ |

Đây là các phiên bản thực hành được dựng lại theo trình tự môn học. Mỗi thư mục tự chạy, không cần sao chép mã từ tuần trước. Dùng Docker Desktop, SDK .NET 10 và PowerShell 7. Mở thư mục tuần 2–6, nhấn Chay.cmd và đợi Docker hoàn tất. Thử lại sẽ tạo một chiến dịch mới. Để dừng, mở terminal trong đúng thư mục tuần và chạy `docker compose down`. Dữ liệu PostgreSQL vẫn còn trong volume.

Client là ứng dụng console. Các cổng API lần lượt từ 18102 đến 18106. Chỉ dùng cục bộ với dữ liệu giả, chưa có xác thực. Tuần 6 dùng Mailpit, không cần mật khẩu email. Khi nộp, dùng riêng thư mục tuần theo yêu cầu của lớp.
