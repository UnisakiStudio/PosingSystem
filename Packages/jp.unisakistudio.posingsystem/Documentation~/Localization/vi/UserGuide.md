# Unisaki Posing System 3.2.1 — Hướng dẫn tiếng Việt

Unisaki Posing System là lõi chung cho Kawaii Posing, Cool Posing và các công cụ liên quan.
Cài sản phẩm đã mua cùng lõi này bằng VCC hoặc ALCOM. Dùng Unity 2022.3,
VRChat Avatars SDK 3.10.4+, Modular Avatar 1.16.2+ và NDMF 1.14.8+.

## Ngôn ngữ

Chọn **Language / 言語** ở đầu Inspector của công cụ. Một lựa chọn điều khiển
Inspector và menu VRChat được tạo. Tải avatar lên lại sau khi đổi ngôn ngữ.
Lựa chọn gần nhất được nhớ cho dự án khác thuộc cùng người dùng hệ điều hành trên máy này.
Nếu chưa lưu lựa chọn, công cụ theo ngôn ngữ hệ điều hành và dùng tiếng Anh khi không hỗ trợ.
Tất cả công cụ tạo dáng và avatar dùng chung một ngôn ngữ. Thay đổi trong Inspector của bất kỳ công cụ nào sẽ cập nhật tùy chọn chung; lựa chọn ngôn ngữ riêng của từng avatar không được sử dụng. Tùy chọn ngôn ngữ không đồng bộ sang PC khác. Nút ngôn ngữ chỉ xuất hiện ở bước xác nhận cài đặt đầu tiên khi chưa lưu ngôn ngữ. Các lần đổi ngôn ngữ sau được thực hiện trong Inspector.

## Thiết lập avatar

Chọn avatar trong Scene có VRC Avatar Descriptor tại Hierarchy, rồi chọn
**Unisaki Studio > Thêm Kawaii Posing** hoặc **Thêm Cool Posing**. Áp dụng thiết lập sẵn
khớp avatar nếu được đề nghị. Inspector có các thẻ **Tính năng**, **Tư thế** và **Thiết lập avatar**.
Chọn tư thế và điều khiển tùy chọn muốn dùng, chỉnh cho vừa rồi tải lên như thường.
Dùng **Cập nhật dữ liệu tạo trước** sau thay đổi nếu bạn dùng cache dữ liệu tạo trước.

## Chỉnh sửa menu hình tròn và tạo thư mục

Kéo mục từ danh sách vào vòng tròn để đặt cùng một điều khiển ở nhiều nơi. Khi thêm một tính năng đang tắt, tính năng đó sẽ được bật. Nhập tên thư mục, nhấn + rồi kéo các mục vào đó. Mở phần chọn tư thế để xem các tư thế đang bật theo loại. Với tư thế nằm ngoài loại ban đầu, hãy mở mục tương ứng trong menu của trò chơi rồi chọn tư thế bên trong.

Bạn có thể đặt cùng một mục trong nhiều menu. Kéo bản cuối cùng vào thùng rác sẽ tắt tính năng tương ứng. Bật lại tính năng trong thẻ tính năng để khôi phục mục.

## Hướng dẫn chi tiết

Mở **Hướng dẫn** trên Inspector của sản phẩm đã mua để đọc ngoại tuyến bằng ngôn ngữ đã chọn.
`Documentation~/UserGuide.en.html` của sản phẩm gồm cài đặt, chỉnh vừa avatar,
điều khiển VRChat, sửa tư thế, bộ nhớ tham số, cập nhật và khắc phục sự cố.
Tên tư thế chuẩn được dịch để hiển thị; tên tùy chỉnh, tên avatar, tên tệp tài nguyên,
tên đối tượng đã lưu và mã định danh tham số giữ cách viết gốc.
Có thể chọn ba mươi ngôn ngữ. Inspector, hộp thoại cài đặt, tên tư thế chuẩn
và menu được tạo có danh mục hiển thị đầy đủ cho mọi lựa chọn. Tài liệu ngoại tuyến được cung cấp cho từng ngôn ngữ có thể chọn.

[Tham khảo nhanh 30 ngôn ngữ](../../QuickReference/index.html) gồm giải thích tính năng và bảng tên tư thế chuẩn. Đây là tài liệu ngắn gọn; dùng mục lục ngôn ngữ để đọc tài liệu đầy đủ.

## Giấy phép và hỗ trợ

Dùng trình cài tải từ cửa hàng nơi bạn mua sản phẩm. Giấy phép sản phẩm
giữ cách lưu registry/tệp riêng người dùng hiện có và tách biệt EditorPrefs.
Đọc thỏa thuận gốc đi kèm gói. Thỏa thuận hệ thống chung tiếng Anh hiện có
là bản dịch tham khảo; thỏa thuận từng sản phẩm cũng được cung cấp riêng.

Hỗ trợ: https://help.unisakistudio.jp/
Hướng dẫn minh họa (tiếng Nhật): https://docs.unisakistudio.jp/
