## 2026-11-05T04:35:38Z

Implement and update the tutorial popup UI for production in Project-Rocket using the specified UI assets, layout adjustments, and English localization with rich text highlights.

Integrity mode: development

## Requirements

### R1. Tutorial Popup Panel & Button Styling
- Panel popup menggunakan sprite `Assets/_Project/Art/UI/MainMenuButtonFrame_Solid.png` dan ukuran panel dibuat lebih lebar.
- Tombol (button) menggunakan sprite `Assets/_Project/Art/UI/PlayButton_Solid.png`.
- Ukuran font teks pada tombol adalah 30px, dan ukuran dimensi tombol disesuaikan secara proporsional dengan font.

### R2. Layout, Spacing & Padding
- Berikan jarak (spacing dan padding yang rapi) antara gambar/ilustrasi tutorial dengan teks tutorial agar tata letak terlihat proporsional dan tidak berdekatan.

### R3. Teks, Lokalisasi & Rich Text Highlight
- Terjemahkan seluruh konten tutorial ke dalam Bahasa Inggris (English).
- Berikan teks highlight warna merah (`#FF2E8A`) menggunakan tag rich text TextMeshPro (TMPro) untuk hal-hal penting (misalnya kontrol, aksi krusial, atau nama objek).
- Teks deskripsi dan teks tombol harus rapi dan terstruktur dengan baik (tulisan tombol/cue tekan nantinya akan diganti dengan image icon oleh pengguna).

### R4. Prefab & Script Integration
- Periksa prefab `TutorialPopupScreen` (atau `TutorialScreen` yang sudah ada di `Assets/_Project/Prefabs/UI/` atau di Scenes) serta skrip / data terkait seperti `TutorialData` jika diperlukan.
- Pastikan perubahan terintegrasi dengan baik dan tidak ada error kompilasi di Unity.

## Acceptance Criteria

### Visual Assets & Dimensions
- [ ] Panel tutorial popup menggunakan sprite `Assets/_Project/Art/UI/MainMenuButtonFrame_Solid.png`.
- [ ] Lebar panel tutorial popup lebih lebar dibanding ukuran sebelumnya.
- [ ] Tombol tutorial menggunakan sprite `Assets/_Project/Art/UI/PlayButton_Solid.png`.
- [ ] Ukuran font tombol diatur 30px dan ukuran tombol proporsional terhadap ukuran font.
- [ ] Terdapat jarak (spacing/padding terukur) yang memisahkan elemen gambar ilustrasi tutorial dan teks tutorial.

### Content & Localization
- [ ] Seluruh teks dan deskripsi tutorial disajikan dalam Bahasa Inggris.
- [ ] Kontrol penting, aksi krusial, dan nama objek pada teks tutorial menggunakan tag TMPro warna merah `#FF2E8A` (misal `<color=#FF2E8A>...</color>`).
- [ ] Teks deskripsi dan tombol rapi dan siap untuk substitusi icon tanpa merusak tata letak.

### Build & Integrity
- [ ] Prefab UI dan/atau ScriptableObject TutorialData tersimpan dan terbarui tanpa missing references.
- [ ] Tidak ada error kompilasi di konsol Unity (`unity_get_compilation_errors` bersih / 0 compilation errors).


## 2026-11-05T04:50:20Z

[User Follow-up Request]
Authoritative request updated at: .agents/teamwork/ORIGINAL_REQUEST.md

User update regarding tutorial PC button icons:
Pengguna telah menambahkan icon tombol di folder Assets/_Project/Art/Icon/ untuk tutorial PC. Mohon sesuaikan tutorial pop up (atau tutorial cue/display) menggunakan icon-icon ini:
- W: Assets/_Project/Art/Icon/IconButton_W.png
- A: Assets/_Project/Art/Icon/IconButton_A.png
- D: Assets/_Project/Art/Icon/IconButton_D.png
- Arrow Up: Assets/_Project/Art/Icon/IconButton_ArrowUp.png
- Arrow Left: Assets/_Project/Art/Icon/IconButton_ArrowLeft.png
- Arrow Right: Assets/_Project/Art/Icon/IconButton_ArrowRight.png

Pastikan sprite diimport dengan benar dan diintegrasikan ke sistem tutorial popup / cue icons sesuai kebutuhan.


## 2026-11-05T04:51:51Z

[User Follow-up Request]
Authoritative request updated at: .agents/teamwork/ORIGINAL_REQUEST.md

Additional user requirement for tutorial popup animation:
Pengguna meminta penambahan animasi transisi pada popup tutorial:
1. Saat pertama kali muncul: tidak langsung muncul tiba-tiba (snap), melainkan ada animasi pop-in / scale-in yang halus.
2. Saat tombol Continue ditekan: tidak langsung hide seketika, melainkan memainkan animasi pop-out window (scale down / punch out) sebelum screen dinonaktifkan / gameplay dilanjutkan.

Mohon integrasikan animasi pop-in dan pop-out window ini ke dalam TutorialPopupScreen (menggunakan coroutine / tween / unscaled time agar responsif saat paused).


## 2026-11-05T04:56:08Z

[User Follow-up Request]
Authoritative request updated at: .agents/teamwork/ORIGINAL_REQUEST.md

User request regarding visual output:
Pengguna meminta hasil akhir diverifikasi dan ditunjukkan melalui screenshot (atau rekaman visual) yang memperlihatkan:
1. Tampilan popup tutorial yang baru (lebar, panel sprite baru, button baru, spacing rapi, TMPro highlight merah, teks bahasa Inggris, dan icon PC W/A/D/Arrows).
2. Tampilan transisi pop-in/pop-out jika memungkinkan.

Catatan aturan proyek: Folder Assets/Screenshots/ hanya untuk inspeksi sementara dan harus dibersihkan setelah inspeksi selesai, jangan dimasukkan ke git.


## 2026-11-09T22:40:02Z

Bagi tugas subagent sesuai dengan domain masing-masing agar tidak ada technical depth: Gameplay & Puzzle Specialist, Core & Architecture Specialist, Presentation & Audio Specialist, dan Quality & Build Auditor. Lakukan perbaikan 5 temuan hasil audit kode tanpa mengubah gameplay mechanic, input feel, scene, puzzle rules, atau merusak font SDF asset.

Integrity mode: development

## Requirements

### R1. Gameplay & Puzzle Domain (`Assets/_Project/Scripts/Gameplay/`)
- Hapus refleksi ilegal di SwitchPadWire: Pada `Assets/_Project/Scripts/Gameplay/Puzzle/SwitchPadWire.cs` (sekitar line 365-369), hilangkan penggunaan `System.Reflection` (`typeof(Door).GetField("switchPad", BindingFlags.Instance | BindingFlags.NonPublic)`) dan ganti dengan pemanggilan properti publik `door.SwitchPad` yang sudah ada pada `Door.cs` (`if (door.SwitchPad == parentSwitchPad)`).
- Sesuaikan pemanggilan deprecated API Unity 6 CS0618 di `SwitchPadWire.cs` (sekitar line 357) dengan memanggil `FindObjectsByType` tanpa parameter `FindObjectsSortMode` yang obsolete.

### R2. Core & Architecture Domain (`ProjectRocket.Core` & `ProjectRocket.App`)
- Hapus subsistem input mati (Dead Code / YAGNI) beserta file `.meta` masing-masing:
  - `Assets/_Project/Scripts/Core/Input/MovementInput.cs`
  - `Assets/_Project/Scripts/App/Input/IMovementInputSource.cs`
  - `Assets/_Project/Scripts/Core/Events/MovementInputEventChannel.cs`
  - `Assets/_Project/Data/EventChannels/MovementInputEventChannel.asset`
  Pastikan arsitektur game tetap berjalan menggunakan `RocketControlInput` / `IRocketInputSource` / `RocketControlInputEventChannel`.
- Hapus interface hantu `IBoxColorProvider` dari `Assets/_Project/Scripts/Core/Puzzle/IPuzzleVisualInterfaces.cs` karena tidak memiliki implementasi di proyek dan tidak pernah dipakai.

### R3. Presentation & Audio Domain (`ProjectRocket.Presentation`)
- Sesuaikan pemanggilan deprecated API Unity 6 CS0618 tanpa parameter `FindObjectsSortMode` yang obsolete pada:
  - `Assets/_Project/Scripts/Presentation/UI/MobileNavigationUtility.cs` (sekitar line 84)
  - `Assets/_Project/Scripts/Presentation/Camera/LevelCameraFitter.cs` (sekitar line 669)
- Tambahkan penanganan / guard pada `Assets/_Project/Scripts/Presentation/Audio/AudioPlayer.cs` (atau event definition `Assets/_Project/Data/Audio/Events/sfx_thruster_loop.asset`) agar tidak mencetak LogWarning berulang tiap frame saat roket menyalakan thruster ketika klip audio belum diisi di event definition.

### R4. Quality, Build & Verification Domain
- Jalankan `dotnet build` untuk seluruh csproj dalam proyek dan pastikan 100% kompilasi lolos dengan 0 error dan tanpa warning CS0618 terkait FindObjectsSortMode.
- Jalankan seluruh EditMode unit tests dan pastikan 100% lolos dengan 0 error.
- Jaga integritas non-fungsional: JANGAN merubah gameplay mechanic, input feel, scene, atau puzzle rules yang sudah ada, serta JANGAN menyentuh atau merusak asset font Fredoka SDF (`Fredoka SDF`).

## Acceptance Criteria

### Gameplay & Puzzle
- [ ] Penggunaan System.Reflection untuk membaca field switchPad di SwitchPadWire diganti dengan properti publik `door.SwitchPad`.
- [ ] Pemanggilan FindObjectsByType di SwitchPadWire tidak lagi memicu warning CS0618.

### Core & Architecture
- [ ] File MovementInput.cs, IMovementInputSource.cs, MovementInputEventChannel.cs, MovementInputEventChannel.asset beserta file .meta masing-masing terhapus bersih dari repositori.
- [ ] Interface IBoxColorProvider terhapus bersih dari IPuzzleVisualInterfaces.cs.
- [ ] Sistem input game tetap menggunakan RocketControlInput / IRocketInputSource / RocketControlInputEventChannel.

### Presentation & Audio
- [ ] Pemanggilan FindObjectsByType di MobileNavigationUtility dan LevelCameraFitter tidak lagi memicu warning CS0618.
- [ ] AudioPlayer memiliki guard sehingga tidak ada spam LogWarning saat thruster menyala ketika sfx_thruster_loop tidak memiliki audio clip.

### Quality & Build Integrity
- [ ] `dotnet build` pada seluruh csproj lolos dengan 0 error kompilasi.
- [ ] Semua EditMode unit test lolos 100% dengan 0 error.
- [ ] Asset font Fredoka SDF tidak mengalami modifikasi.
- [ ] Gameplay mechanics, input feel, scene files, dan puzzle rules tidak diubah.


## 2026-11-09T22:48:07Z

Parent has provided Graphify instructions and pre-audit relationship verification:

Graphify is generated at `graphify-out/graph.json` (2,809 nodes, 7,114 edges).
Subagents can run:
- `python -m graphify query "<question>"`
- `python -m graphify explain "<type/class/interface>"`
- `python -m graphify path "<nodeA>" "<nodeB>"`
- After modifying code files: `python -m graphify update .`

Pre-audit graph findings from parent:
1. `MovementInput`: Only connected to `MovementInputEventChannel` and `IMovementInputSource` (degree 8, 0 external incoming references). 100% safe to delete.
2. `IBoxColorProvider`: Degree 1, zero implementations across codebase. 100% safe to delete.
3. `SwitchPadWire`: Connected to `SwitchPad.cs`, `Door.cs`, `SwitchPadWireEditor.cs`. Replacing `Door.switchPad` reflection with `door.SwitchPad` is confirmed safe and aligned.

Ensure subagents (workers/reviewers/auditors) leverage graphify for instant verification and run `python -m graphify update .` post-edit.
