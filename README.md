# Pokedaichien_Unity — Thư viện Tài nguyên Unity 6 (6000.6.10f1 URP)

Dự án Unity 6 độc lập chứa toàn bộ tài nguyên đã chuyển đổi và tổ chức từ thư mục nguồn `C:\Users\Admin\Downloads\Pokedaichien` (thư mục nguồn hoàn toàn nguyên vẹn, không bị chỉnh sửa/xóa).

## Yêu cầu mở dự án
- **Unity Editor:** `6000.6.10f1` (Universal Render Pipeline `17.6.0`)
- **Packages đã cấu hình trong `Packages/manifest.json`:**
  - `com.unity.cloud.gltfast` (`6.14.1`) — Import gốc `.glb`/`.gltf` (3D Mesh, SkinnedMesh, Rig/Bones, Textures, Materials, AnimationClips)
  - `com.unity.render-pipelines.universal` (`17.6.0`)
  - `com.unity.ugui` (`2.6.0`), `com.unity.2d.sprite` (`1.0.0`), `com.unity.inputsystem` (`1.20.1`), `com.unity.nuget.newtonsoft-json` (`3.2.1`)

## Cấu trúc thư mục `Assets/`
- `Assets/Models/` — Toàn bộ mô hình 3D `.glb` tự chứa (Pokémon, Characters/Fashion, Mounts, Dolls, Effects 3D, 23 Complete Maps, 488 Modular City Props, 1,238 Modular World Props, Stage Pedestals, Exported 3D, UmodelExport, PSK/PSKX đã chuyển đổi).
- `Assets/Textures/` — Toàn bộ texture tách từ GLB, texture bản đồ/thành phố/nhân vật, ảnh preview 3D, screenshots.
- `Assets/Materials/` — Toàn bộ Material URP `.mat` chuẩn Unity 6 đã gán sẵn shader URP & texture GUID.
- `Assets/Animations/` — AnimationClips `.anim` cho 18 Animated Avatars (đã tạo sẵn) + toàn bộ clip skeletal 3D trích xuất tự động từ GLB.
- `Assets/Audio/` — 9 nhạc nền BGM (`.mp3`, Streaming) và 1,340 hiệu ứng âm thanh / tiếng kêu Pokémon (`.ogg`).
- `Assets/UI/` — Toàn bộ icon túi đồ, kỹ năng, bí truyền, avatar, khung avatar, 18 Sprite Sheet avatar động đã cắt khung (Multiple Sprite), mảnh Pokémon, sticker Bá Chủ/Cộng Hưởng/Dynamax, danh hiệu, HUD chính, hình nền, Android res và 4 font `.ttf`.
- `Assets/Effects/` — 835 texture Skill VFX giải mã + 280 texture UModel VFX + 825 mesh 3D VFX `.glb`.
- `Assets/Data/` — 24 cơ sở dữ liệu `.json` chuẩn (gồm `stats_data.json` & `menu_data.json` chuyển từ `.js`), 1,171 cấu hình timeline VFX `.json`, 7,204 mô tả material UE3 (`.ue3.txt`), danh sách roster và báo cáo kiểm định (`Assets/Data/Catalog/`).
- `Assets/Prefabs/` — 18 UI Prefab Avatar động (đã tạo sẵn) + toàn bộ Prefab 3D & ParticleSystem VFX tự động tạo khi mở Unity 6.
- `Assets/Scenes/` — 4 Scene URP đã đăng ký sẵn trong Build Settings:
  1. `01_AssetLibraryShowcase.unity` — Trình duyệt 3D Asset Library tương tác (Play Mode để xem toàn bộ model, xoay camera, đổi animation, nghe nhạc/SFX).
  2. `02_PokemonGallery.unity` — Phòng trưng bày 3D Pokémon.
  3. `03_CharactersAndMountsGallery.unity` — Trưng bày Nhân vật, Thời trang, Thú cưỡi & Doll.
  4. `04_WorldMapsShowcase.unity` — Xem 23 bản đồ 3D hoàn chỉnh.
- `Assets/Scripts/` — Script Runtime (`PokedaichienAssetCatalog`, `PokedaichienAssetMetadata`, `PokedaichienDatabaseLoader`, `AnimatedAvatarPlayer`, `PokedaichienShowcaseBrowser`) & Editor (`PokedaichienAssetPostprocessor`, `PokedaichienLibraryBuilder`).
- `RawUnconvertibleAssets/` *(ngoài `Assets/`)* — Lưu trữ nguyên vẹn toàn bộ file gốc không thể import trực tiếp vào Unity (`.upk`, `.tfc`, `.psa`, `.psk`, `.pskx`, `.fst.png`, `.jst`, `.dex`, `.so`, `.arsc`, `.gif`, 9 ảnh test lỗi...) kèm `UNCONVERTIBLE_MANIFEST.md` giải thích rõ từng định dạng.

## Quy trình tự động khi mở trong Unity 6
1. Mở Unity Hub → **Add project from disk** → chọn `D:\SourcesPokeMaster\Pokedaichien_Unity`.
2. Unity 6 tự động tải `com.unity.cloud.gltfast` và import toàn bộ 4,623 file `.glb`.
3. `PokedaichienLibraryBuilder` (`[InitializeOnLoad]`) sẽ **tự động chạy 1 lần** để trích xuất toàn bộ 4,623 Prefab 3D, toàn bộ AnimationClip 3D, 835+ ParticleSystem VFX Prefab, cập nhật `PokedaichienAssetCatalog.asset`, dựng 4 Scene trưng bày đầy đủ và xuất báo cáo kiểm định `Assets/Data/Catalog/unity_validation_report.json`.
4. Bạn cũng có thể chạy lại bất kỳ lúc nào qua menu **`Pokedaichien -> 1. Build All Prefabs, Animations, Catalog & Scenes (Full Pipeline)`**.
