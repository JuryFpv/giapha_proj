# Project Rules: Hệ thống Quản lý Gia Phả (ASP.NET Core & SQL Server)

## 1. Tech Stack & Architecture
- **Framework:** ASP.NET Core 8+ (Razor Pages hoặc MVC) + Bootstrap 5 + Vanilla JS.
- **Database:** SQL Server. Sử dụng EF Core (Code-First) cho CRUD và Dapper cho truy vấn đệ quy (CTE).
- **Auth:** ASP.NET Core Identity với 3 Roles cố định: `Admin`, `Member`, `Guest`.
- **UI/UX:** Giao diện trang trọng, chữ rõ ràng, dễ dùng cho người lớn tuổi.

## 2. Database & SQL Server Constraints (BẮT BUỘC)
- Các bảng chính: `Persons`, `Marriages`, `ParentChild`, `MediaFiles`, `ClanInfo`.
- **Tránh lỗi SQL Server Multiple Cascade Paths:** Khi cấu hình Fluent API trong `ApplicationDbContext` cho `Marriages` (HusbandId, WifeId) và `ParentChild` (ChildId, FatherId, MotherId), BẮT BUỘC đặt `.OnDelete(DeleteBehavior.Restrict)` hoặc `.OnDelete(DeleteBehavior.NoAction)` cho các khóa ngoại trỏ về `Persons`.

## 3. Quy tắc Bảo mật & Nghiệp vụ
- **Bảo mật người còn sống:** Nếu người dùng chưa đăng nhập hoặc chỉ có quyền `Guest`, tầng Service/DTO bắt buộc phải ẩn (trả về null/empty) các trường: `Phone`, `Address`, `BirthDate` chi tiết và `PrivateNotes` của những bản ghi có `IsAlive = true`.
- **Âm lịch:** Luôn dùng `System.Globalization.ChineseLunisolarCalendar` để tính và quy đổi ngày giỗ Âm lịch sang Dương lịch (xử lý được tháng nhuận).

## 4. Quy trình làm việc của Agent
- Sau khi tạo hoặc sửa Entity/DbContext, luôn chủ động chạy `dotnet build` và `dotnet ef migrations add` để kiểm tra lỗi ngay lập tức.
- Không tự ý xóa dữ liệu mẫu (Seed Data) khi cập nhật schema.
