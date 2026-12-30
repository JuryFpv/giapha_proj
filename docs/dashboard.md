# Dashboard gia phả

## Bố cục trang chủ đơn giản (cập nhật mới nhất)

Trang `/` hiện dùng bố cục cố định hai cột: bên trái bản đồ/phân bố nhân khẩu theo huyện hoặc xã (kèm tỉnh để không gộp địa danh trùng tên); bên phải giới thiệu gia phả, người sáng lập, liên hệ. Trên màn hình nhỏ xếp dọc. Bỏ hiển thị hero lớn, bốn biểu đồ tròn, lịch giỗ và tư liệu ở Home; các trang nghiệp vụ vẫn giữ nguyên. Cấu hình DashboardBlocks cũ được giữ nguyên trong CSDL, nhưng không điều khiển bố cục Home đơn giản này.

Tên dòng họ, thủy tổ và địa chỉ từ đường lấy từ Phả ký (`/ClanHistoryEdit`). Người sáng lập gia phả **không mặc định là thủy tổ**. Các nội dung công khai bổ sung được cấu hình tại mục `HomePage` trong appsettings hoặc biến môi trường: `HomePage__Introduction`, `HomePage__FounderName`, `HomePage__FounderDescription`, `HomePage__ContactName`, `HomePage__ContactPhone`, `HomePage__ContactEmail`. Để trống sẽ hiện trạng thái đang cập nhật; không lấy số điện thoại/địa chỉ cá nhân làm liên hệ công khai. Chỉ nhập thông tin đã được đồng ý công bố.

Chưa có Google API key/Map ID thì vùng trái là khung chờ có thông báo, **không phải bản đồ Việt Nam đã hoàn thiện**. Guest chỉ xem tổng hợp địa bàn, không nhận tọa độ/ID/tên thành viên; không tự geocode Address. Bản đồ, ranh giới và hai quần đảo vẫn có giới hạn như mô tả bên dưới. Không thay Entity/DbContext hoặc schema trong lần đổi bố cục này.

Các phần dưới đây ghi lại tính năng và kiểm thử của các đợt trước; mô tả bố cục nhiều khối/biểu đồ không còn là bố cục Home hiện tại.

## Đã triển khai

- `/`: khối tổng quan dùng bốn biểu đồ tròn: còn sống/đã mất, phân bố thành viên theo đời, loại tư liệu theo quyền xem, mức cập nhật tâm địa bàn. Mỗi biểu đồ có mẫu số riêng, chú thích bên trái với số lượng và %, tooltip và hỗ trợ Tab; có trạng thái chưa có dữ liệu. Các khối vùng/tỉnh vẫn dùng thanh ngang hoặc bảng; lịch giỗ 60 ngày tới và tư liệu mới giữ nguyên.
- `/Admin/Dashboard`: Admin thêm/gỡ, đổi loại nội dung, tiêu đề, thứ tự, bật/tắt và chọn thanh ngang/bảng. Cấu hình dùng chung và lưu CSDL. Gỡ khối không xóa thành viên hay tư liệu. Thứ tự bằng nhau được sắp tiếp theo mã khối.
- Form tạo/sửa thành viên: địa bàn hiện tại, tên cũ, vùng, tọa độ tâm địa bàn, xác nhận Admin. Không tự suy đoán vị trí từ Address và không tự cập nhật tên địa bàn sau sáp nhập.
- Member/Admin mở **Google Maps** khi đã cấu hình, chấm đỏ + gom cụm theo mức zoom, kích thước cụm theo số người; điểm trùng tọa độ mở danh sách, không jitter/spiderfy. Danh sách liên kết hồ sơ vẫn xem được khi chưa cấu hình hoặc không tải được nền.
- Khách/Guest chỉ nhận thống kê tỉnh/thành; handler `/?handler=Markers` trả 403. Kiểm tra quyền còn thực hiện ở service. Trang chủ và handler không được cache.

## Chưa hoàn tất: nguồn bản đồ Việt Nam chính thức

Chưa có lớp ranh giới tỉnh/thành được kiểm chứng đầy đủ về giấy phép, địa giới và thể hiện Hoàng Sa/Trường Sa. Vì vậy **chưa triển khai tô xanh polygon tỉnh/thành và chưa khẳng định đáp ứng yêu cầu bản đồ Việt Nam chuẩn**. Các nhãn tỉnh màu xanh hiện là danh sách thống kê, không phải lớp bản đồ thay thế.

Bản đồ không tự mở. Người có quyền phải bấm nút để tải Google Maps JavaScript API chính thức. Không chèn hai nhãn quần đảo để thay cho dữ liệu địa lý đã kiểm chứng; chưa xác nhận nền Google đáp ứng yêu cầu này. Mạng bị chặn hoặc mất kết nối có thể khiến nền không tải được; có thông báo lỗi ngay tại bản đồ.

Nguồn đã khảo sát nhưng **không đưa vào ứng dụng**: geoBoundaries VNM ADM1, Public Domain, dữ liệu đại diện năm **2008**, 64 đơn vị. Không dùng làm ranh giới hành chính hiện hành. Metadata: https://www.geoboundaries.org/api/current/gbOpen/VNM/ADM1/ .

Để hoàn thiện: chọn nguồn ranh giới có giấy phép rõ ràng, kiểm tra trực quan và dữ liệu hai quần đảo, thống nhất mã tỉnh với địa bàn cũ/mới, rồi thêm lớp polygon. Không lấy dữ liệu tọa độ thành viên để tạo lớp công khai.

## Dữ liệu vị trí

1. Admin vào Thành viên → Sửa → Địa bàn định cư.
2. Nhập tỉnh/thành, vùng; huyện nếu có hoặc xã/phường. Tên cũ ghi ở ô riêng.
3. Chỉ nhập **tâm địa bàn**, không nhập GPS/số nhà. Chưa kiểm chứng thì bỏ trống cả hai tọa độ và ô xác nhận.
4. Muốn đặt chấm phải có đủ cặp tọa độ, tỉnh, huyện hoặc xã/phường và xác nhận Admin. Muốn gỡ vị trí: xóa cả cặp tọa độ và bỏ xác nhận.

Thống kê bao gồm người còn sống và đã mất, không khẳng định là dân số thực tế hiện nay. Mỗi hồ sơ có một địa bàn định cư. Thiếu vùng/tỉnh được tính “Chưa xác định”; thiếu tâm địa bàn được tính “Chưa có vị trí”. Admin cần thống nhất cách viết tên tỉnh; tên nhập tự do chưa được chuẩn hóa theo danh mục hành chính.

## Cấu hình Google Maps

### Chỉnh sửa bằng tài khoản Admin

Đăng nhập Admin → trang chủ → **Cấu hình Google Maps**, hoặc mở `/Admin/GoogleMaps`. Nhập API key và Map ID rồi lưu; lần tải Home tiếp theo áp dụng ngay, không cần restart. Ô key luôn trống: để trống giữ key hiện tại, nhập mới để thay. Có tùy chọn tắt/xóa cấu hình đang dùng. Trang có kiểm quyền Admin, antiforgery và no-store.

Cấu hình được bảo vệ bằng ASP.NET Data Protection tại `App_Data/google-maps.protected` (ngoài wwwroot); không sửa appsettings, không thay schema. Thư mục phải cho tài khoản chạy ứng dụng quyền ghi và giới hạn quyền đọc ở hệ điều hành. Cấu hình qua UI ưu tiên hơn appsettings/biến môi trường, kể cả khi đã tắt (giá trị trống ghi đè, không tự quay về key môi trường).

Khi sao lưu/chuyển máy/container, cần giữ cả file cấu hình **và key ring ASP.NET Data Protection**; triển khai nhiều instance cần chia sẻ file/key ring và cơ chế đồng bộ phù hợp (lưu file hiện tại dành cho một instance). Không commit App_Data hoặc key ring. Key vẫn xuất hiện trong trình duyệt người được xem bản đồ theo thiết kế Google; bắt buộc hạn chế referrers/API trên Google Cloud.

Đã kiểm thử 11 trường hợp HTTP/lưu trữ trên DB và thư mục tạm: Admin mở form, no-store, CSRF, key không echo, bảo vệ lưu trữ, áp dụng ngay, giữ key khi bỏ trống, cập nhật Map ID, đầu vào sai không ghi đè, tắt cấu hình. Dùng key giả, không gọi Google hoặc bật billing.

1. Tạo/chọn dự án Google Cloud, bật billing và **Maps JavaScript API**. Kiểm tra hạn mức miễn phí, giá và thiết lập quota/giám sát chi phí trước khi triển khai: https://developers.google.com/maps/documentation/javascript/usage-and-billing . Không mặc định dịch vụ miễn phí không giới hạn; cảnh báo ngân sách không tự chặn chi phí.
2. Tạo API key dành cho trình duyệt, giới hạn HTTP referrers đúng miền/port và API restrictions chỉ Maps JavaScript API theo nhu cầu. Tạo **Map ID loại JavaScript** cho Advanced Markers.
3. Cấu hình bằng biến môi trường `GoogleMaps__ApiKey` và `GoogleMaps__MapId` hoặc user-secrets với khóa `GoogleMaps:ApiKey`, `GoogleMaps:MapId`. Không commit key vào appsettings; key trình duyệt sẽ hiển thị cho người có quyền nên restrictions là bắt buộc.
4. Khởi động ứng dụng theo quy trình triển khai. Thiếu một trong hai giá trị sẽ hiện “chưa được cấu hình”, không tải Google. Danh sách vị trí vẫn hoạt động cho Member/Admin.

Không dùng tile Google không chính thức, không che attribution. Khi người dùng bấm mở, trình duyệt kết nối Google và gửi dữ liệu kỹ thuật/vùng bản đồ đang xem; marker, tên và liên kết hồ sơ được dựng phía trình duyệt bằng dữ liệu nội bộ. Không gọi geocoding địa chỉ hay tự gửi Address để xác định vị trí. Khách/Guest không nhận cấu hình panel hoặc script marker từ trang chủ và không truy cập được endpoint tọa độ.

Code gom cụm nằm ở `wwwroot/js/map-clustering.js`, không dùng CDN clustering. Các tệp Leaflet cũ và license vẫn được giữ nhưng trang Home không còn tải chúng.

## Ảnh đại diện

- Admin vào `/Persons/Edit/{id}` → **Ảnh đại diện** → chọn JPG/PNG/WebP → **Lưu ảnh đại diện**. Form ảnh độc lập với form thông tin; không lưu những thay đổi chưa gửi ở form bên dưới.
- Tối đa 5 MB, 16 triệu điểm ảnh, mỗi cạnh tối đa 8000 px. Kiểm tra nội dung trước khi giải mã, chỉ lấy khung đầu, tự xoay EXIF, xuất JPEG tối đa 640 px và loại EXIF/XMP/IPTC/ICC. Không nhận SVG/GIF.
- Ảnh công khai trên hồ sơ/cây gia phả. Nút **Gỡ ảnh** chuyển về SVG mặc định; thay/gỡ ảnh không xóa tệp cũ do có thể được tham chiếu nơi khác. Cần chính sách dọn tệp riêng nếu vận hành lâu dài.
- Bấm ảnh ở thẻ cây hoặc hộp tiểu sử để xem trọn ảnh; nút Đóng/Escape đóng cửa sổ xem. Chưa có ảnh/ảnh lỗi dùng ảnh mặc định. Chỉ chấp nhận URL ảnh local, không tự tải ảnh từ miền bên ngoài.
- Dùng trường `Person.AvatarUrl` sẵn có, không thay Entity/DbContext và không cần migration mới cho đợt ảnh/biểu đồ/Google.

## Migration và khởi chạy

Migration mới: `20261229080456_AddDashboardAndSettlement`. Chỉ thêm cột vào Persons, thêm bảng DashboardBlocks và sáu khối mặc định; không xóa seed thành viên, quan hệ hoặc tư liệu.

Ứng dụng hiện dùng SQLite theo cấu hình sẵn có, không đổi sang SQL Server trong tính năng này. Các FK Persons trong Marriages/ParentChild giữ nguyên Restrict.

Sao lưu CSDL trước khi nâng cấp. Dừng instance theo quy trình của bạn rồi `dotnet run --project GiaPhaWeb` từ thư mục gốc; startup hiện có sẽ áp dụng migration. Không chạy hai phiên dùng chung CSDL trong lúc nâng cấp. Bản kiểm thử của agent dùng CSDL riêng, không cập nhật app.db thật.

Đợt dashboard trước: 63 kiểm tra Service/HTTP đạt về migration, quyền, DTO công khai, tọa độ, CRUD cấu hình, CSRF và bảo toàn seed. Kiểm thử cụm Leaflet trước đây không được coi là kiểm thử Google.

Đợt ảnh/pie/Google: build Debug thành công; 39 kiểm tra Service/HTTP đạt trên CSDL tạm và kho ảnh giả lập, gồm upload, quyền, tệp hỏng/quá lớn/kích thước lớn, reencode, bỏ metadata, gỡ/thay ảnh giữ tệp cũ, DTO cây, mẫu số biểu đồ theo quyền, CSRF và thông báo thiếu cấu hình Google. Trình duyệt đã kiểm tra chú thích trái, trạng thái 0/100%, mở ảnh mặc định từ thẻ/hộp tiểu sử và focus cửa sổ ảnh. Chưa có API key/Map ID nên **chưa kiểm thử Google thực tế end-to-end**. Build còn cảnh báo giấy phép SixLabors.ImageSharp; cần xử lý giấy phép phù hợp trước Release.

Đã kiểm tra nâng cấp trên bản sao nhất quán của app.db (nguồn mở read-only qua SQLite Backup API): giữ nguyên 10 thành viên, 6 quan hệ cha mẹ–con và số tư liệu; tạo đủ sáu khối. Không áp dụng migration vào CSDL thật.
