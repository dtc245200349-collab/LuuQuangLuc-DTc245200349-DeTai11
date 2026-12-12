# NotifyLab Studio

## Prompt thiết kế

Thiết kế lại NotifyLab, ứng dụng quản lý chiến dịch email, theo phong cách dashboard hiện đại và ấm áp. Giữ nền than chì người dùng đã chọn, dùng cam đào làm màu hành động chính và tím nhạt làm màu phụ. Bố cục rõ ràng: sidebar gọn, tiêu đề có phân cấp, hero minh họa phong bì bằng CSS, ba thẻ số liệu, bảng chiến dịch dễ đọc. Làm mới trang đăng nhập với hai cột và thông điệp ngắn. Nút có hover/active tinh tế, dialog có nền mờ, input có focus rõ. Responsive 390px; tắt chuyển động khi prefers-reduced-motion. Không thêm số liệu giả, không đưa chi tiết kỹ thuật vào luồng sử dụng, giữ nguyên các thao tác nghiệp vụ và ID DOM đang được JavaScript sử dụng.

## Hiện thực và kiểm tra

- Minh họa CSS, không tải ảnh/font từ dịch vụ ngoài; tương thích CSP hiện có.
- Thẻ tổng hợp tính từ các chiến dịch trên trang hiện tại và ghi rõ phạm vi đó, không trình bày như thống kê toàn hệ thống.
- Giữ màu than chì, bổ sung cam đào/tím và hiệu ứng nhẹ; hỗ trợ giảm chuyển động.
- Edge headless trên bộ thử nghiệm Mailpit tại cổng 15080: đăng nhập, tải dữ liệu thật, nút hero mở dialog, tạo bản nháp, xem chi tiết, mobile 390px, giảm chuyển động và đăng xuất đều đạt. Không có pageerror JavaScript. Không bắt đầu gửi chiến dịch trong lần thử giao diện.
- API đã build Docker thành công. Không thay đổi logic gửi, database hoặc SMTP.

Ảnh thực từ trình duyệt: [desktop](images/studio-dashboard.png), [mobile](images/studio-mobile.png), [đăng nhập](images/studio-login.png), [tạo chiến dịch](images/studio-create.png), [chi tiết](images/studio-detail.png).

Muốn xem bản mới ở bộ dự án thông thường, chạy lại Chay-NotifyLab.cmd để rebuild API; tải lại trình duyệt sau khi chạy xong. Bản xem thử riêng: http://localhost:15080 (admin / notifylab_demo_admin), chỉ dùng dữ liệu demo Mailpit.
