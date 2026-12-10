# TinyRoom — Ghi chú chuyển source sang dự án khác

Cập nhật: 2026-12-09. Đọc file này trước khi copy code/asset sang dự án mới.

## 1. Môi trường gốc
- Unity 6000.3.15f1, URP 17.3 (renderer Universal/forward, `Assets/Settings/Mobile_RPAsset`), màn dọc.
- Package cần có: `com.unity.inputsystem` 1.19, `com.unity.render-pipelines.universal` 17.3, `com.unity.ugui` (TextMeshPro), `com.unity.timeline`.
- Plugin: DOTween Pro 1.0.375 (`Assets/Plugins/Demigiant`) + `Assets/Resources/DOTweenSettings.asset`. Code dùng DOTween ở hầu hết view.
- Không cần mang sang: `com.coplaydev.unity-mcp` (công cụ AI), `Assets/TutorialInfo`, `My project (1)/`.

## 2. Bố cục `Assets/_Project/`
| Thư mục | Nội dung | Mang sang |
|---|---|---|
| `Scripts/` (Core, Data, Gameplay, Gameplay/Room, UI, Editor) | Toàn bộ code, namespace `TinyRoom.<Thư mục>` | Có |
| `RefGame/` | **Toàn bộ art/âm thanh lấy từ game ref** — sẽ thay | Chỉ khi còn dùng art cũ |
| `RefGame/Ref/` | Sprite trích bằng UnityPy (`UI/`, `Items/`, `Backgrounds/`, `Fonts/`, `sprite_import.json`) | |
| `RefGame/RefRip/` | Prefab/material/sprite/shader AssetRipper (giữ GUID) | |
| `RefGame/Audio/` | SFX + nhạc | |
| `Art/Shaders/` | `ItemOutline.shader/.mat` — viền vàng highlight (của dự án) | Có |
| `Art/VFX/` | Trail bay (`ItemFlyTrail.prefab`) — từ gói VFX đã mua (Pixel Arsenal) | Có (bên thứ 3, đã mua) |
| `Data/` | `Levels/level_N.json`, `item_shapes.json`, `item_names.json` | Có |
| `ScriptableObjects/RoomArtLibrary.asset` | Thư viện sprite/level, builder tự điền | Có (hoặc để builder tạo lại) |
| `Prefabs/` (`RoomItem`, `ItemFlight`) | Builder tự tạo lại | Không bắt buộc |
| `Scenes/Gameplay.unity` | **Do builder sinh ra** — không sửa tay | Không — chạy builder |

## 3. Dựng scene
- Menu `TinyRoom/Build Gameplay Scene` (`Scripts/Editor/GameplaySceneBuilder.cs`) dựng lại toàn bộ `Scenes/Gameplay.unity` từ prefab trong `RefGame/RefRip` và gán mọi reference. Chạy lại sẽ ghi đè scene.
- Mọi đường dẫn asset nằm ở đầu builder: `Root`, `RefGameRoot`, `RipRoot`, `AudioFolder`, `UiSpriteFolder`, `ItemSpriteFolder`, `BackgroundFolder`. Đổi thư mục → sửa ở đây và ở `RefSpriteImporter.RefRoot/MetaFile`.
- Builder tìm object con **theo tên gốc của prefab ref** (vd `UI/Top`, `RoomHud/Tray/Slot0`), sau đó ở bước cuối `RenameSceneObjects` đổi sang tên mới (bảng `SceneObjectNames`). Khi thay prefab art mới: cập nhật các đường dẫn `Find(...)` trong builder theo cấu trúc prefab mới và sửa bảng đổi tên.
- `RefSpriteImporter` (AssetPostprocessor) tự set PPU/pivot/border cho PNG trong `RefGame/Ref/` theo `sprite_import.json`. Art mới không nằm ở đó thì tự set import settings.

## 4. Thay art game ref bằng art mới
1. Giữ nguyên **tên sprite** hoặc cập nhật dữ liệu: sprite món đặt tên `<loại>-<số>` (vd `1121-4`), level/`item_shapes.json` tham chiếu theo tên này; nền theo tên trong `Backdrop` của level.
2. Polygon chạm của món ở `item_shapes.json` (theo pixel sprite) — đổi sprite phải sinh lại shape.
3. Tên loại hiển thị trên giỏ/khay lấy từ `item_names.json`.
4. Prefab UI (HUD, giỏ, khay, dialog, booster) đang là prefab ref trong `RefGame/RefRip` — thay bằng prefab mới thì sửa các hàm `Setup*` trong builder.
5. Sau khi thay xong có thể xoá cả `RefGame/`.

## 5. Định dạng dữ liệu
- Level (`JsonUtility` → `StageData`): `StageNo, Label, Backdrop, TimeCap, Tier, BoardWidth, Requests[{Category, Amount}], Pieces[{Key, Variant, X, Y, SizeX, SizeY, Rotation}]`. `Tier` 0 thường / 1 HARD / 2 SUPER_HARD (đổi theme). `TimeCap` hiện không dùng (game không có timer).
- Level giải mã từ game ref có khóa cũ → **đổi khóa trước khi thả vào `Data/Levels`**: `LevelNumber→StageNo, Title→Label, Background→Backdrop, TimeLimit→TimeCap, Difficulty→Tier, PlayAreaWidth→BoardWidth, Orders→Requests, Items→Pieces, Type→Category, Count→Amount, Id→Key, Kind→Variant, ScaleX→SizeX, ScaleY→SizeY, Angle→Rotation`. Builder tự nạp mọi `level_N.json`.
- PlayerPrefs: `TinyRoom.LevelIndex` (level đang chơi), `TinyRoom.TapGuideDone`, `TinyRoom.PinchGuideDone` (vẫn đọc key cũ `LEVEL_TAP_TUTORIAL`, `LEVEL_PINCH_TUTORIAL` để không mất trạng thái save cũ).

## 6. Quy ước cần giữ
- Thứ tự vẽ: phòng là SortingGroup order -100; HUD giỏ/khay ~ -1..42 (+200..203 cho miệng giỏ); món đang bay 200..228; trail 197/198; tooltip khay 540; tay gợi ý 550.
- Booster mỗi màn reset 3 lượt (chưa lưu kho); không có timer, chỉ thua khi khay đầy.

## 7. Bảng đổi tên (tên trùng game ref → tên hiện tại)
Dùng khi đối chiếu code/tài liệu cũ.
- Type: `LevelData→StageData`, `LevelOrderData→StageOrderData`, `RoomItemData→ClutterItemData`, `RoomGeometry→ShapeMath`, `RoomItemModel→ClutterItem`, `RoomItemView→ClutterItemView`, `RoomView→SceneBoard`, `BasketView→OrderBoxView`, `TraySlotView→HoldSlotView`, `BoosterBarView→PowerUpDock`, `BoosterButtonView→PowerUpButtonView`, `RoomClearView→StageClearFx`, `GameState→PlayPhase` (Active/Cleared/Lost), `FailReason→LoseCause` (HoldFull), `BoosterType→PowerUpKind` (Lens/Grab/Wand).
- Member chính: `ClutterItem` (`Alive→IsActive, Type→Category, Sprite→Art, View→Visual, Position→Pos, Scale→Size, Angle→Rotation, Id→Key, Index→Order, Contains→HitTest`); `ShapeMath` (`IsCovered→IsHidden, Inside→ContainsPoint, DistanceTo→DistanceToShape, BoundsOf→GetBounds, ToWorld→ToWorldPoint`); `ClutterItemView` (`Init→Setup, Renderer→Body, PlayCannotMove→PlayBlocked, PlayPunch→PlayBounce`); `OrderBoxView`/`HoldSlotView` (`Mouth→Opening, ItemTarget→DropPoint, UnlockButton→OpenButton, PlayLand→PlayReceive, PlayUnlock→PlayOpen…`).
- GameObject trong scene: xem `SceneObjectNames` trong builder (vd `RoomHud→OrderPanel`, `Basket0→OrderBox0`, `Tray→HoldBar`, `Slot0→HoldSlot0`, `BoosterBar→PowerUpDock`, `LevelWinDialog→WinPopup`, `Logo-*→Emblem*`). Tên chung chung (`Root`, `Left`, `Right`, `Icon`, `Text`, `Background`…) giữ nguyên.
