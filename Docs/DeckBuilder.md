# Deck Builder

Mở **Deck Builder** từ menu chính hoặc mở scene DeckBuilder trực tiếp. Bên trái là bản xem lớn. Bên phải là thư viện ở trên và bộ bài ở dưới. Có thể kết hợp tìm theo tên hoặc mã thẻ, chọn màu và lọc loại thẻ. Kéo ngang, dùng con lăn hoặc bấm mũi tên để xem thêm thẻ trong từng hàng. Khi phím điều hướng chọn ô ngoài vùng hiển thị, hàng bài tự cuộn để đưa ô đó vào khung.

**Add to deck** và **Remove** lưu bản nháp trên máy ngay khi thay đổi. Phím **+** và **−** cũng hoạt động khi ô tìm kiếm đã mất focus. Bộ bài chứa tối đa 40 lá và tối đa 3 bản mỗi mã. Thanh dưới bộ bài hiển thị tổng số lá theo màu trên thang 40. **Details** phóng to bản ghép và hiện hiệu ứng dưới dạng chữ. Trong màn chi tiết, có thể chuyển giữa mặt thẻ, bản in và ảnh cận cảnh tùy tài nguyên của từng thẻ.

## Cách ghép mặt thẻ

Dự án cũ lấy tranh và dữ liệu theo mã, cắt vùng tranh khi chỉ có bản in rồi ghép với khung và chữ. Battle giữ cùng luồng dữ liệu. Tranh nằm trên một lớp ảnh, khung trong suốt ở lớp riêng và tên, cost, cấp, BP cùng số bản sao được Unity vẽ theo kích thước hiện tại. Khi phóng to, Unity dựng lại các lớp và lấy trực tiếp texture nguồn. Texture ảnh thẻ dùng độ phân giải nguồn và tắt mipmap. Tranh và ảnh tách nền giữ tỷ lệ gốc.

| Tệp theo mã | Vai trò |
| --- | --- |
| Picture/Art/26RBS01-003.png | Tranh riêng ưu tiên cho mặt thẻ |
| Picture/OverFrame/26RBS01-003.png | Bản in cho nút Print và nguồn dự phòng để lấy vùng tranh |
| Picture/Closeup/26RBS01-003.png | Ảnh nền trong cho nút Close-up hoặc lớp tranh dự phòng |
| Data/Cards/catalog.json | Tên, màu, cost, cấp, BP, hiệu ứng và vùng lấy tranh |
| Assets/Texture/DeckBuilder/Frames/ | Sáu phôi Spirit từ bộ ảnh được gửi, chọn theo trường màu trong danh mục |
| Assets/Texture/DeckBuilder/CardFrame.png | Khung chung cho Magic và các thẻ thiếu phôi tương ứng |

Vùng lấy tranh dùng tọa độ chuẩn hóa với gốc dưới trái. Đặt ảnh PNG hoặc JPEG theo đúng mã rồi mở lại Deck Builder để làm mới bộ nhớ ảnh. Bản build Windows và Linux chép dữ liệu thẻ và ảnh vào các thư mục tương ứng cạnh tệp chạy.

Bộ phôi có sáu màu mặc định, với bản xanh lá đậm và bản vàng có biểu tượng dạng tinh thể được chọn ở Inspector của scene DeckBuilder. Vùng minh họa trong phôi là alpha trong suốt. Unity ghép tranh bên dưới và đặt cost, tên, cấp, BP cùng hiệu ứng lên trên. Tỷ lệ phôi lấy từ kích thước texture nguồn.

## Tài nguyên hiện có

- Scud Beast, Burukureiten và Roppu=Yāra dùng bản in tiếng Nhật đúng mã đã có trong kho dự án. Vùng tranh được tách sang PNG và giữ nguyên pixel.
- Varudigaiyā dùng ảnh nền trong từ đúng tệp ZIP đã gửi.
- Sáu mã còn lại có dữ liệu từ ảnh tham chiếu. Khi có tệp ảnh đúng mã, Deck Builder sẽ tự ghép.
