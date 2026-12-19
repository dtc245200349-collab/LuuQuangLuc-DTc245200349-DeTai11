# NotifyLab · Tuần 3 — Cập nhật tiến độ qua SignalR

Lưu Quang Lực · dtc245200349 · CNTT K23E

Client vào nhóm theo mã chiến dịch trước khi start. API kiểm tra thay đổi mỗi 400 ms và đẩy Progress. REST đọc lại kết quả cuối nếu lỡ sự kiện.

## Chạy thử
Cần .NET SDK 10, Docker Desktop Linux containers và PowerShell 7. Trong thư mục tuần chạy `./Chay.ps1` hoặc dùng các lệnh sau.

```powershell
docker compose up -d --build
dotnet run --project Client
docker compose logs --tail 30
docker compose down
```

Chờ API trả 200 ở http://localhost:18103/campaigns trước khi chạy Client. [requests.http](requests.http) dùng với REST Client. Tạo trước, start một lần, đợi Pending về 0 rồi gọi retry-failed. Gọi start lần hai trả 409. ID không tồn tại trả 404.

Kỳ vọng 4 dòng đầu vào còn 3 địa chỉ. Lần đầu Sent 2, Failed 1 vì địa chỉ retry+ mô phỏng lỗi. Lần sau Sent 3, Failed 0. Chỉ địa chỉ lỗi có attempts bằng 2.
Tuần này mô phỏng gửi trong API, không gửi email.


## Minh chứng

[Log chạy client](ket-qua.txt).
