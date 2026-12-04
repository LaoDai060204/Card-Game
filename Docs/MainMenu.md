# Main Menu Battle

Mở `Assets/Scenes/Boot.unity` rồi bấm **Play** để vào menu. Dùng chuột hoặc phím lên xuống để chọn. **Enter / A** mở chế độ, **Esc / B** mở hoặc đóng xác nhận thoát.

## Chỉnh bố cục

Mở [BattleMainMenu.prefab](../Assets/Prefabs/UI/BattleMainMenu.prefab) trong Prefab Mode. Canvas có kích thước tham chiếu 1920 × 1080. Tọa độ trong bảng tính từ góc trên trái.

| Lớp | Vị trí và hành vi |
| --- | --- |
| Backdrop | `MainMenuBackdrop.png` phủ vùng 16:9, với nền xanh đậm và các mảng tam giác. |
| Nhân vật | `Duelist.png`, vòng `Orbit.png` và lớp `MenuParticles.png` là ba object riêng. Đặt sprite đứng trong vùng X 101, Y 138, rộng 811 và cao 867. |
| Hồ sơ | Góc trên trái có khung lục giác dùng `Mask`, tên, và huy hiệu hình thoi. Avatar trang bị trong Customization được nạp khi mở menu. |
| Ví | Góc trên phải hiển thị số dư BC. |
| Sáu nút | Các ô chạy từ X 1040, Y 181, mỗi ô 790 × 112 và bước dọc 130 px. Khung, biểu tượng và chữ là các lớp riêng. Khung vàng và lớp sáng đi theo nút đang được chọn. |
| Thanh phím | Cạnh dưới hiển thị **A Select**, **B Back** và phím bàn phím. |
| Hộp xác nhận | Nằm trên cùng khi mở. Khi đóng, focus quay lại nút đã chọn. |

Các khung menu trong [Assets/UI/BattleKit/Sprites](../Assets/UI/BattleKit/Sprites) được nhập dưới dạng sprite 9-Slice. Ảnh nhân vật và hiệu ứng nằm trong [Assets/Texture/MainMenu](../Assets/Texture/MainMenu). Bố cục trống trong [MainMenu.json](../Assets/UI/BattleKit/Layouts/MainMenu.json) dùng cho lệnh tạo prefab TextMeshPro của UI Kit.

Để nối thêm chế độ, thêm scene đích vào Scene List trong Build Profiles rồi điền **Destination Scene** trên nút trong prefab.
