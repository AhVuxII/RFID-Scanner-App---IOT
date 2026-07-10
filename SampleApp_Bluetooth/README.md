# RFD8500 RFID Scanner App

Ứng dụng mẫu xây dựng bằng .NET MAUI để tương tác với công nghệ RFID Zebra. Ứng dụng hỗ trợ quét tag, kiểm kê hàng hóa và phân loại kết quả quét theo mục tiêu đã định trước.

## Tính năng chính

- Quét và hiển thị mã tag
- Dò khoảng cách cho một hoặc nhiều tag được chỉ định
- Cho phép thêm tag thủ công để dò
- Chế độ Inventory: phân loại kết quả thành
  - Expected (Thẻ mà quản lý yêu cầu quét)
  - Found (Các thẻ đã quét được)
  - Not Expected (Thẻ không có trong danh sách yêu cầu quét)

## Yêu cầu hệ thống

- Visual Studio 2022
- Workload .NET MAUI
- Android SDK hoặc Windows SDK phù hợp
- Thiết bị Android/Windows để chạy thử
- Thư viện Zebra RFID SDK nếu bạn build cho nền tảng Android

## Cách chạy

1. Mở project bằng Visual Studio.
2. Chọn file dự án [SampleApp_Bluetooth.csproj](SampleApp_Bluetooth.csproj).
3. Kết nối thiết bị với máy tính bằng cáp USB.
4. Bật chế độ nhà phát triển trên điện thoại và bật "Gỡ lỗi qua USB".
5. Nhấn F5 để build và cài đặt ứng dụng lên thiết bị.

> Lưu ý: trên Android, hãy chọn chế độ truyền file thay vì chỉ sạc (Phần chỉnh sẽ hiện trên thông báo đẩy của điện thoại).

## Cấu trúc thư mục chính

- [Views](Views) – các màn hình giao diện người dùng
- [Services](Services) – các dịch vụ và giao diện RFID
- [Models](Models) – các model dữ liệu
- [Platforms](Platforms) – mã nền tảng cho Android và Windows

## Ghi chú

Dự án hiện đang hỗ trợ các nền tảng:

- Android
- Windows
