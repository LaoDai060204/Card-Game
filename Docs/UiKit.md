# Battle UI Kit

Bộ khung Unity gồm sáu bố cục trống 1920 × 1080. Tệp nền, sprite khung và cấu hình bố cục nằm trong [Assets/UI/BattleKit](../Assets/UI/BattleKit). Các nền và khung có thể dùng riêng trong Photoshop, Unity hoặc trình chỉnh sửa ảnh.

## Mở các màn đã tích hợp

Mở `Assets/Scenes/Boot.unity`, bấm Play và chọn chế độ từ Main Menu. Story Mode có đoạn mở đầu đọc từng trang. Free Battle có sáu hồ sơ đối thủ để chọn. Ranked Match hiển thị hồ sơ và trạng thái ghép trận ngoại tuyến. Customization lưu lưng bài, playmat và avatar trên máy. Avatar đã trang bị xuất hiện trong Main Menu và Ranked Match.

Dùng phím mũi tên hoặc tay cầm để di chuyển qua các ô đối thủ và avatar. Khung xem toàn thân cập nhật theo ô đang chọn. Trong Customization, bấm **Equip** để lưu avatar. Khi quay lại Main Menu, focus trở về chế độ vừa mở.

Mở [BattleModeAssets.asset](../Assets/Texture/ModeScreens/BattleModeAssets.asset) trong Inspector để chỉnh tên, bộ bài hiển thị, độ khó, màu nhấn, ảnh vuông và ảnh toàn thân trong cùng một mục **Roster**. Ảnh toàn thân giữ tỷ lệ của tệp nguồn. Giữ thứ tự các mục nếu muốn avatar đã lưu trên máy tiếp tục trỏ đến đúng nhân vật.

Các scene chế độ đọc bố cục trong `Layouts` và dùng chung bộ khung với prefab mẫu. Đấu CPU và ghép trận online cần luồng đấu và dịch vụ tương ứng.

| Bố cục | Thành phần |
| --- | --- |
| Main Menu | Vùng nhân vật, avatar lục giác, ô rank hình thoi, thanh số dư và sáu nút chế độ. |
| Online Ranked Match | Bảng hồ sơ, khung huy hiệu và tiến trình, hai khung đối thủ, ô nhãn VS và nút tìm trận. |
| Story Mode | Ba thanh chương, hai biểu tượng khóa, khung minh họa, khung thoại và nút bắt đầu. |
| Free Battle | Sáu ô đối thủ ở lưới ba cột, hai hàng. Bảng thông tin có năm vị trí hiển thị sao và ô tên bộ bài. |
| Customization | Ba tab, bản xem trước lưng thẻ, lưới bốn cột, ba hàng và dấu chọn ô đầu. |
| Deck Builder | Khung xem thẻ bên trái, thanh tiêu đề và phím tắt màu bạc, hai dải thẻ cuộn ngang. Ô số lượng bộ bài nằm ở đầu dải dưới. |

## Tạo prefab trong Unity

1. Mở dự án bằng Unity 6000.0.24f1. Nếu dự án chưa có tài nguyên phông mặc định TMP, chọn **Window → TextMeshPro → Import TMP Essential Resources** để thêm phông trước khi đặt chữ.
2. Chọn **Battle → UI Kit → Create Editable Prefabs**. Unity tạo sáu prefab trong `Assets/UI/BattleKit/Prefabs`. Có thể mở từng prefab để chỉnh nội dung hoặc kéo vào scene đang dựng. Lệnh bỏ qua prefab đã có để giữ các chỉnh sửa của bạn.
3. Điền thuộc tính `Text` trên từng ô TextMeshPro. Gán texture cho `Artwork` và bật component Raw Image. Với nút, gắn sự kiện `On Click` vào luồng của màn hình. Dùng EventSystem của scene để thao tác.
4. Các ô đối thủ và vật phẩm dùng `GridLayoutGroup`. Hai hàng Deck Builder có `ScrollRect` ngang và thanh cuộn. Thay các ô mẫu bằng view lấy dữ liệu từ `Data/Cards/catalog.json` và lớp ghép thẻ hiện có. Ô số lượng nhận giá trị từ bộ bài đang chỉnh.

Sáu prefab là bộ mẫu giao diện để gắn dữ liệu và sự kiện khi dựng từng màn.

## Dùng PNG riêng

- `Sprites` gồm nền 1920 × 1080 và PNG trong suốt. Tệp `.meta` của khung giữ độ phân giải và các cạnh 9-Slice. Với nút và viền có border, chọn **Image Type → Sliced**. Biểu tượng dùng **Simple**.
- `Layouts` lưu từng vùng theo `[x, y, rộng, cao]` tính từ góc trên trái. Canvas thu phóng theo 1920 × 1080 và giữ tỷ lệ 16:9.
- ZIP tải về có sáu ảnh canvas trống trong `Preview` và các lớp PNG theo từng màn trong `Slices`. Tên lớp theo thứ tự phần tử trong JSON. Các vùng dành riêng cho chữ hoặc ảnh chưa có nền dùng ô giữ chỗ trong prefab.
