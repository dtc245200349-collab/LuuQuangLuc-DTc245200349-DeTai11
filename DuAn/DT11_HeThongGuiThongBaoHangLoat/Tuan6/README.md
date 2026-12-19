# NotifyLab · Tuần 6 — RabbitMQ và hai worker gửi email

Lưu Quang Lực · dtc245200349 · CNTT K23E

Mỗi địa chỉ có một job. Hai worker chia việc với prefetch 1 và ACK sau commit. Khi broker lỗi, API giữ Pending trong PostgreSQL và thử kết nối lại. Job quá 2 phút chưa xong có thể phát lại. Khóa dòng giúp bỏ qua việc đã hoàn tất. SMTP và PostgreSQL không chung giao dịch nên vẫn có rủi ro gửi trùng nếu sập ngay sau SMTP.

## Chạy thử
Cần .NET SDK 10, Docker Desktop Linux containers và PowerShell 7. Trong thư mục tuần chạy `./Chay.ps1` hoặc dùng các lệnh sau.

```powershell
docker compose up -d --build
dotnet run --project Client
docker compose logs --tail 30
docker compose down
```

Chờ API trả 200 ở http://localhost:18106/campaigns trước khi chạy Client. [requests.http](requests.http) dùng với REST Client. Tạo trước, start một lần, đợi Pending về 0 rồi gọi retry-failed. Gọi start lần hai trả 409. ID không tồn tại trả 404.

Kỳ vọng 4 dòng đầu vào còn 3 địa chỉ. Lần đầu Sent 2, Failed 1 vì địa chỉ retry+ mô phỏng lỗi. Lần sau Sent 3, Failed 0. Chỉ địa chỉ lỗi có attempts bằng 2.
Xem thư tại http://localhost:18168 và RabbitMQ tại http://localhost:18167 (student / local_lab). Thử dừng worker bằng `docker compose stop worker`, start chiến dịch qua REST rồi chạy `docker compose start worker`. Sent nghĩa là Mailpit nhận thư.


## Minh chứng

[Log chạy client](ket-qua.txt). Lỗi FIELDS_ON_CORRECT_TYPE là ca cố ý truy vấn trường không tồn tại. Mã 400 là kết quả thử tiêu đề vượt giới hạn. [Thử dừng và bật lại worker](phuc-hoi.json). Lần start đầu trả 202, lần hai trả 409. Hai việc chờ được xử lý hết sau khi bật lại. Mailpit có tổng cộng 5 thư gồm 3 từ client và 2 từ ca phục hồi.
