# Battle Spirits CrossOver · Unity 6000.0.24f1

## Mở dự án

Chọn Windows x64 và mở `Assets/Scenes/Boot.unity`. Dùng Addressables Play Mode Script **Use Asset Database** khi làm việc với prefab nguồn. Giữ Data, Picture, Sound, Platforms và Puzzle ngang cấp Assets. Bản dựng cần kèm các thư mục ngoài hoặc dùng bộ ảnh dự phòng trong StreamingAssets. Bản này tái sử dụng danh mục 62 lá và bốn deck từ commit fbffa9d14; giao thức replay và LAN CrossOver phân biệt với bản Standard tám bước.

## Đường dẫn và tham chiếu Inspector

| Hệ thống | Mã và tham chiếu |
|---|---|
| Boot và điều hướng | `Assets/Scripts/MDPro3/Game/Boot.cs`, `Program.cs`. Giữ tham chiếu Main, Managers, các Servant và Addressables hiện có. |
| Adapter engine | `Assets/Scripts/MDPro3/Duel/IDuelEngine.cs`, `BattleSpiritsEngine.cs`, `CoreWrapper.cs`. Adapter được session tạo cho từng trận, puzzle và replay. Không gắn các lớp C# thuần lên GameObject. |
| Dữ liệu | `Assets/StreamingAssets/BattleSpirits/cards.json` là catalog runtime. `Assets/Scripts/MDPro3/Game/CardRenderer/BSCardData.cs` đọc dữ liệu cho UI. Với ảnh tranh gốc, đặt `artKind` thành `illustration`. Bản in dùng `printed`. Mã thẻ là chuỗi, giữ cả dấu gạch và tiền tố. |
| Card Builder | `Assets/Scripts/MDPro3/Game/CardRenderer/CardBuilderBattleSpirits.cs`. CardImageLoader dựng Canvas và các đối tượng TMP khi cần. Sáu PNG khung đặt ở `Assets/Texture/CardFrames/Resources/BattleFrames/<color>.png`; dùng Texture Type Default. Art và Closeup là PNG ngoài Unity, đặt ở `Picture/Art/<id>.png`, `Picture/Closeup/<id>.png`. |
| Thẻ trên sân | `Assets/Scripts/MDPro3/Duel/GameCardMono.cs` nhận snapshot của quân và `Assets/BattleSpirits/Runtime/Visuals/BattlePaperActor.cs` điều khiển DOTween. Runtime tự gắn component vào transform lá bài. |
| Free Battle | `Assets/Scripts/MDPro3/UI/ServantUI/SoloSelectorUI.cs` và `Assets/Prefabs/ServantUI/SoloSelectorUI.prefab`. Giữ các khóa ElementObjectManager cũ; giao diện mới được tạo trong ShowEvent. Chọn một trong các deck đã nạp, sau đó START BATTLE. |
| Appearance | `Assets/Scripts/MDPro3/UI/ServantUI/AppearanceUI.cs` và prefab cùng tên. Sleeve, Playmat và Avatar dùng lần lượt các danh sách Protector, Field, Face của Items. |
| Deck | `DeckEditorUI.cs`, `DeckSelectorUI.cs` trong cùng thư mục và hai prefab tương ứng. DeckView và CardDetailView phải giữ tham chiếu ElementObjectManager gốc. Hai dải bài chuyển trang qua LB/RB, ZL/ZR. Chọn lá ở dải trên để thêm, dải dưới để bỏ. Y xem chi tiết. |
| Shop | `Assets/Scripts/MDPro3/UI/ServantUI/OnlineServantUI.cs`, prefab OnlineServantUI. Tab dùng tham chiếu ToggleMyCard và PageMyCard. Mỗi lần mở lấy năm lá từ set đang chọn. Số bản nhận được lưu cục bộ dưới CrossOver.Collection. |
| HUD | Prefab `Assets/Prefabs/ServantUI/OcgCoreUI.prefab`; mã hiển thị ở `Assets/BattleSpirits/Runtime/Integration/BattleDuelHud.cs` và `Assets/Scripts/MDPro3/UI/ServantUI/BattleDuelUI.cs`. Rank ghi ở PlayerPrefs CrossOver.Rank. Replay và Puzzle không cấp điểm. |
| Giao diện dùng chung | `Assets/Scripts/MDPro3/UI/ServantUI/CrossOverPanels.cs` tạo các control dưới prefab sở hữu chúng. Giữ EventSystem/Input System của Main và các action Submit/Cancel gốc. |

Sáu chân dung trong `Assets/Resources/CrossOverPortraits/` tương ứng sáu nhân vật trong PDF. Sáu đối thủ chia sẻ bốn công thức deck đã kiểm tra. Chỉnh liên kết ở bảng Recipes trong CrossOverPanels. Unity Editor tự bổ sung mặt bài còn thiếu vào Picture/Art từ StreamingAssets, gồm chuyển JPG sang PNG. Menu Tools → Battle Spirits → Install missing external pictures chạy lại bước này, giữ ảnh người dùng đã thay.

## Kiểm tra trong Unity

1. Đi từ Boot qua Main tới Solo, chọn đối thủ rồi Start Battle. Theo dõi đủ bảy step, Core thêm vào Reserve, Flash trước/sau block và cấp BP sau chuyển Core.
2. Trong Deck Editor, thêm/bỏ lá, chuyển trang cả hai dải, mở chi tiết bằng Y, lưu và mở lại deck.
3. Trong Online, mở tab Booster Shop, đổi set và lật năm lá. Thắng một trận, kiểm tra rank chỉ cộng một lần. Mở replay và xác nhận rank giữ nguyên.
4. Thử một PNG đã in, sau đó thử bản ghi khai báo illustration để xác minh thứ tự khung, art và TMP trong chính URP 17.0.3.
5. Kiểm tra lại trên Windows x64 với gamepad vật lý, Unity Play, Addressables build và IL2CPP. Các bước này cần chạy trên máy có Unity Editor.

## Kiểm tra luật độc lập

Từ gốc repo với .NET SDK 10: `dotnet run --project Tools/Tests/CrossOver/CrossOver.csproj`. Bài này nạp catalog và deck thật, đi qua đúng bảy step, kiểm tra Core đầu trận, đổi lượt và ẩn bài đối phương. Bộ kiểm thử Standard cũ trong lịch sử sử dụng tám step. Catalog hiện có Spirit, Nexus, Magic; Brave và Ultimate có thể biểu diễn trong model hiển thị nhưng chưa có hành vi kết hợp/triệu hồi riêng đã xác minh. Burst hỗ trợ profile sau mất Life với hiệu ứng draw/count khai báo rõ trong dữ liệu; 62 lá hiện có không khai báo profile này.

Items giữ danh sách gốc trong ScriptableObject và thêm các mục Battle Spirits. Icon gốc dùng địa chỉ Addressables, còn icon do catalog Battle Spirits cung cấp dùng bộ nạp ảnh cục bộ. Sáu nhân vật sử dụng bảng Recipes để chọn một trong bốn bộ bài. Độ khó Expert hoặc Standard truyền trực tiếp tới bot; hai nhân vật có thể dùng cùng deck.

### Ảnh thẻ tự thay

Với `artKind: "auto"` (mặc định), PNG vuông hoặc ngang được coi là tranh để ghép khung. Ảnh dọc được giữ nguyên. Đặt `"illustration"` cho tranh dọc chưa có chữ và `"printed"` cho mặt thẻ đã in với tỉ lệ bất thường. Deck Editor, Shop và sân đấu dùng cùng quy tắc. Có sáu khung màu cho mỗi loại Spirit, Nexus và Magic. Chuyển thư mục làm việc của shortcut không đổi vị trí Picture của bản Windows.
