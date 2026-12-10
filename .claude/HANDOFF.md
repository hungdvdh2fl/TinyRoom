# HANDOFF — TinyRoom
Cập nhật: 2026-12-09 19:42 · Nhánh: main · HEAD lúc ghi: b0549e6 (toàn bộ việc dưới đây CHƯA commit)

## Đang làm (R đã đạt / chưa đạt)
- Test lại toàn bộ dự án sau đợt đổi tên: ĐẠT gần hết (compile 0 lỗi, 33 prefab/62 material/5 SO không thiếu script/ref; scene 0 ref hỏng; tutorial lv1, chuyển màn, lật khay, tooltip khay, thua + Try Again, Pause/Resume/app nền, gợi ý idle 10s + viền vàng nhịp, 3 booster, trail bật/tắt, mở khóa giỏ 3 + ô 6, lia camera lv3–4, thắng lv1–2, hết lv4 quay về lv1; Console 0 lỗi).
- Chưa đạt/chưa kết luận: thắng lv3–4 bằng robot test bị timeout (giới hạn 400 lượt chạm của script test, state vẫn Active — cần chạy lại với giới hạn lớn hơn); test kéo map bằng chuột giả lập lần này không dịch chuyển (lần trước thì được) — gộp chung với lỗi "kéo map bị giật" bên dưới; kiểm theme HARD lv4 chưa đọc được (script test tìm sai renderer).
- 1 lần duy nhất: thắng lv1 xong game nhảy sang lv3; chạy lại 2 lần không tái hiện (nghi chuột thật bấm Continue lúc test).

## Đã xong, chờ test (trong phiên này)
- Gợi ý idle: giữ viền kính lúp khi gợi ý tắt; khi mọi món cần bị đè thì chỉ vào món bị đè.
- Tooltip tên loại dưới ô khay (TrayTooltipView/Controller), hiện lần lượt, bỏ qua nếu món đã rời khay.
- Highlight = shader viền vàng dùng chung `Art/Shaders/ItemOutline` + nhịp scale/fade (RoomItem → ClutterItemView).
- Trail bay `Art/VFX/ItemFlyTrail.prefab` (Pixel Arsenal, đổi vàng, sao nhạt, vệt 0.2s tắt khi vào giỏ); món xoay ngẫu nhiên ≤380°/s; bỏ bóng khi bay vào giỏ.
- Sửa món lật 2 trục bị lộn ngược khi vào khay/giỏ.
- Art/âm thanh ref chuyển vào `Assets/_Project/RefGame/` (GUID giữ nguyên).
- Đổi tên 15 type + member trùng game ref, khóa JSON level, key PlayerPrefs tutorial (đọc key cũ), 199 GameObject trong scene (builder `RenameSceneObjects`). Ghi chú đầy đủ: `Assets/_Project/MIGRATION_NOTES.md`.

## Làm dở (file + bước đang dừng)
- Lỗi kéo map giật trong Game view (cả khi không bật Magic Hand): đã soát code, giả lập chuột/cảm ứng ở Play Mode đều mượt; chưa có dữ liệu thao tác thật. Bước tiếp: gắn lại bộ ghi tạm (script `rec.cs` trong scratchpad cũ — có thể mất) rồi nhờ user kéo thật trong Game view.

## Bước tiếp theo
- Chạy lại test thắng lv3–4 với giới hạn lớn hơn; kiểm theme HARD lv4 bằng mắt.
- Điều tra lỗi kéo map giật (xem trên).
- Commit đợt này (xem "Lưu ý").

## Câu hỏi đang chờ tôi trả lời
- Không có.

## Lưu ý môi trường
- Unity MCP: server HTTP 127.0.0.1:8080, `set_active_instance TinyRoom@2d973509ebee42b7`. Cuối phiên MCP báo `no_unity_session` (Unity có thể đã đóng).
- PlayerPrefs Editor bị test thay đổi, CHƯA khôi phục: nên xoá `TinyRoom.TapGuideDone`, `LEVEL_TAP_TUTORIAL` và đặt `TinyRoom.LevelIndex=0` để thấy lại tutorial lv1.
- Dựng scene: menu TinyRoom/Build Gameplay Scene (ghi đè Scenes/Gameplay.unity).
- Commit: file .cs đổi tên + thư mục art chuyển sang RefGame hiện ra dạng xoá cũ + thêm mới — commit cả hai, kèm .meta.
- `RefGame/RefRip/Material/UIAdditive.mat` lỗi shader từ lúc rip, không asset nào dùng.
- Không commit: `My project (1)/`.
