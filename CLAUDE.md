# TinyRoom — Sổ tay dự án

- Unity 6000.3.15f1, URP 17.3 (Mobile_RPAsset / PC_RPAsset), Input System 1.19 (+ uGUI/TMP).
- Nền tảng: mobile, màn dọc (chờ xác nhận chi tiết).
- Trạng thái: dự án trống (template URP), đang dựng gameplay theo game ref "Tidy Room" (cùng publisher, được phép dịch ngược và dùng asset).
- Package chính: unity-mcp (CoplayDev), test-framework, timeline. DOTween Pro 1.0.375 ở `Assets/Plugins/Demigiant` (import từ `E:\Package\MyPackage`, bỏ Examples).
- Scene gameplay dựng bằng menu `TinyRoom/Build Gameplay Scene` (Editor/GameplaySceneBuilder.cs) từ prefab gốc đã làm sạch trong `RefGame/RefRip` (AssetRipper, giữ GUID); chạy lại sẽ ghi đè `Scenes/Gameplay.unity`.

## Cấu trúc thư mục
- Code/asset dự án: `Assets/_Project/` (Scripts/Core, Scripts/Gameplay, Scripts/UI, Scripts/Data, Scripts/Editor, Prefabs, Scenes, ScriptableObjects, Art, Audio).
- Toàn bộ art/âm thanh lấy từ game ref nằm trong `Assets/_Project/RefGame/` (`Ref/` sprite UnityPy, `RefRip/` prefab/material AssetRipper, `Audio/`), giữ nguyên tên file gốc (vd `1121-4`, `study_5`) để sau thay. `Art/` chỉ còn asset của dự án (Shaders) và bên thứ 3 (VFX).
- Không đụng: `Assets/TutorialInfo/`, `Assets/Settings/` (của template), `My project (1)/` (thư mục thừa ở gốc, chưa rõ nguồn).

## Quy ước
- Namespace: `TinyRoom.<Thư mục>` (vd `TinyRoom.Gameplay`).
- Class PascalCase, field private `_camelCase`, `[SerializeField] private` cho tham số Inspector.

## Công cụ dịch ngược game ref (ngoài repo)
- Thư mục làm việc tạm: scratchpad của phiên (xapk giải nén, dump Il2CppDumper, level đã giải mã).
- Level `.bytes` của ref: header `TRLV`, AES-256-CBC + HMAC-SHA256; khóa ghép từ 2 mảng 32 byte trong global-metadata.

## Quyết định đã chốt
- Không có timer; chỉ thua khi khay đầy (out of space). TimerView ẩn trong HUD.
