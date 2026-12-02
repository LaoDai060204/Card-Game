# Main menu Battle

## Phân tích ảnh tham chiếu

Ảnh tham chiếu có kích thước 1672 × 941. Tỷ lệ gần 16:9 giúp đặt vùng nhân vật và vùng thao tác cạnh nhau, đồng thời giữ thông tin hồ sơ, số dư và phím điều khiển ở các mép. Tọa độ dưới đây ước lượng từ góc trên trái ảnh.

| Vùng trong ảnh | Vị trí tương đối | Vai trò trong bố cục |
| --- | --- | --- |
| Hồ sơ và số dư | Hồ sơ ở nửa trái của 14% chiều cao đầu. Số dư ở 76–98% chiều ngang | Nhận diện người chơi và đọc số dư trước khi chọn chế độ. Các bảng có nền tối để chữ dễ đọc trên vùng sáng. |
| Nhân vật | Từ khoảng 12–45% chiều ngang, bắt đầu ở 15% chiều cao và kéo xuống chân khung | Tạo trọng tâm bên trái. Silhouette, vùng sáng phía sau và hạt sáng phía trước có thể chuyển động ở tốc độ khác nhau. |
| Cột sáu chế độ | Từ khoảng 56–94% chiều ngang và 19–89% chiều cao | Cùng một trục đọc và vùng bấm. Khoảng cách đều giúp di chuyển bằng phím hoặc tay cầm. Màu vàng và viền sáng xác định lựa chọn hiện tại. |
| Nền hình học và thanh phím | Nền phủ toàn khung. Thanh phím ở 8% chiều cao cuối | Đường chéo hướng mắt về cột thao tác. Thanh chân trang giữ chỉ dẫn ở vị trí ổn định. |

Battle dùng chữ **BATTLE** ở góc trên trái, hồ sơ **Ren** ở cuối cột nhân vật và cụm số dư phía đối diện. Hình nhân vật, biểu tượng, khung và bố cục chi tiết được thiết kế riêng cho Battle.

## Các lớp trong prefab

Canvas dùng kích thước tham chiếu **1920 × 1080**. Mở [BattleMainMenu.prefab](../Assets/Prefabs/UI/BattleMainMenu.prefab) trong Prefab Mode để thấy thứ tự lớp và chỉnh các vùng. Trong bảng sau, X và Y tính từ góc trên trái của khung tham chiếu.

| Thứ tự | GameObject hoặc cụm | Tài nguyên | Vị trí và hành vi |
| --- | --- | --- | --- |
| 1 | Letterbox, 01 Backdrop | Màu canvas và `ArenaBackdrop.png` | Nền đấu trường lấp đầy khung, với ánh sáng phía nhân vật và vùng tối sau cột nút. |
| 2 | 02 Orbit | `Orbit.png` | Lớp alpha sau nhân vật. Tâm vòng khoảng X 479, Y 585. Xoay chậm để tạo chiều sâu. |
| 3 | 03 Duelist | `Duelist.png` | X 165, Y 122, rộng 661, cao 961. Ảnh alpha có nhịp dịch chuyển dọc nhẹ. Hồ sơ lấy cận cảnh bằng UV từ cùng ảnh. |
| 4 | 04 Foreground Sparks | `ForegroundSparks.png` | Lớp alpha phía trước nhân vật, dịch chuyển chậm theo hai trục. |
| 5 | 05 Menu controls → Mode stack | `PlateIdle.png`, `PlateFocus.png`, `FocusLight.png`, `ModeIcons.png` | Cột ở X 1018, bắt đầu Y 156. Nút rộng 821, cao 113 và cách nhau 20 px. Chữ và biểu tượng là object riêng. Viền vàng và ánh sáng chỉ bật ở nút được chọn. |
| 6 | Title, Balance, Player profile, Footer | `HudPlate.png` và chữ Unity | Các vùng thông tin là object riêng, không nằm trong ảnh nền. Hồ sơ hoặc số dư có thể thay qua nội dung Text. Footer hiện phím tắt và trạng thái khi chọn mục. |
| 7 | Exit dialog | Canvas và nút của prefab | Hộp xác nhận ở lớp trên cùng. Khi mở, focus nằm trong hộp. Khi đóng, focus quay về nút đang dùng trước đó. |

Nguồn ảnh nằm trong [Assets/Texture/MainMenu](../Assets/Texture/MainMenu). Các lớp đồ họa đều dùng PNG. `RawImage` hiển thị ảnh, còn hai font Liberation Sans trong [Assets/Fonts/MainMenu](../Assets/Fonts/MainMenu) hiển thị chữ. Khung 16:9 tự co theo vùng an toàn màn hình để giữ các nút và thông tin trong khung.

## Sử dụng và nối màn tiếp theo

- Mở `Assets/Scenes/Boot.unity` rồi bấm Play để vào Main. Có thể mở `Assets/Scenes/Main.unity` trực tiếp để chỉnh.
- Dùng chuột hoặc phím lên xuống để chọn. Enter hoặc nút A để mở. Escape hoặc nút B để mở hoặc đóng hộp thoát.
- Để nối một chế độ, thêm scene đích vào Scene List trong Build Profiles rồi điền **Destination Scene** trên object nút trong prefab. Mỗi nút sẽ hiển thị trạng thái trong thanh chân trang cho đến khi có scene đích hợp lệ.
