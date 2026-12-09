# HANDOFF — TinyRoom
Cập nhật: 2026-12-09 13:32 · Nhánh: main · HEAD lúc ghi: 9dbad00

## Đang làm (R đã đạt / chưa đạt)
- Clone gameplay Tidy Room level 1–4 (gameplay + UI gameplay, asset gốc): đạt, đã chạy Play Mode qua Unity MCP, Console sạch.
- Level 3 (Living room, 209 món) và level 4 (Classroom, HARD, 202 món): đạt — sprite/polygon/tên đủ, mô phỏng giải được với 5 ô khay.
- Camera lia phòng lúc vào màn (từ level 3, thông số gốc 0.8/0.1/1.6/0.1/0.8s InOutSine, trễ 0.3s): đạt. Khác gốc: chạm phòng là dừng lia.
- Theme HARD theo `Difficulty` (DifficultyThemeView): nền số level + khung/ribbon dialog Pause màu tím: đạt. SUPER_HARD (đỏ) có code, chưa kiểm (không có level).
- Timer đã bỏ (phiên khác, đã ghi vào sổ tay).

## Đã xong, chờ test
- Chơi level 3: xem lia camera mượt không, chạm/kéo giữa lúc lia. Level 4: bấm Pause xem màu tím, về level 1 thấy lại màu xanh.
- Nghe âm thanh; chạm/kéo/pinch bằng tay thật; chạy trên Android thật.
- Lần chạm đầu ở level lớn ~28ms (có thể JIT) — chưa đo Profiler.

## Làm dở (file + bước đang dừng)
- Không có code dở. Toàn bộ thay đổi từ 9dbad00 chưa commit.

## Bước tiếp theo (chưa làm, chờ user chọn)
- Thêm level 5+: giải mã level_0000N từ UnityDataAssetPack.apk, thả `Data/Levels/level_N.json` (builder tự nạp), xuất sprite/nền mới, chạy menu Build Gameplay Scene.
- Ghi vào sổ tay: builder tự nạp mọi `level_N.json`; theme theo trường `Difficulty`.
- Còn từ trước: lửa chữ On Fire, huy hiệu tiến độ %, nút bật/tắt trong dialog Pause, lưu kho booster, test EditMode (cần asmdef).

## Câu hỏi đang chờ tôi trả lời
- Có commit/push đợt level 3–4 + lia camera + theme HARD không?

## Lưu ý môi trường
- Unity MCP: instance TinyRoom giờ kết nối vào server HTTP 127.0.0.1:8080 (dùng chung với FL035 — phải set_active_instance TinyRoom@2d973509ebee42b7 trước). Gọi qua script HTTP (scratchpad).
- Dựng lại scene: menu TinyRoom/Build Gameplay Scene (ghi đè Scenes/Gameplay.unity). File .cs mới cần refresh scope "all" để Unity import.
- Asset ref: Art/Ref (sprite UnityPy), Art/RefRip (prefab/material/sprite AssetRipper, giữ GUID).
- Công cụ ngoài repo: AssetRipper E:\Tools\AssetRipper_win_x64_new, Ghidra D:\Tools\ghidra_12.2_PUBLIC, Il2CppDumper D:\Tools\Il2CppDumper. Dữ liệu dịch ngược ở scratchpad phiên (có thể mất) — xapk gốc: C:\Users\dhuy2\Downloads\Tidy_Room_149.xapk.
- Không commit: My project (1)/ (thư mục thừa, chỉ có cache Library).
