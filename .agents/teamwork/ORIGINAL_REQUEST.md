# Original User Request

## Initial Request — 2026-11-09T22:39:04Z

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


## Follow-up — 2026-11-09T22:47:53Z

Instruksi Penggunaan Graphify untuk Tim Audit & Eksekusi:

Graphify telah diinstal dan di-generate di project ini (`graphify-out/graph.json` dan `graphify-out/GRAPH_REPORT.md` dengan 2,809 node, 7,114 edge).
Gunakan graphify untuk memverifikasi referensi dan relasi antar file secara instan:
- Perintah CLI:
  `python -m graphify query "<pertanyaan>"`
  `python -m graphify explain "<nama_tipe/class/interface>"`
  `python -m graphify path "<nodeA>" "<nodeB>"`
- Setelah mengubah file kode, jalankan:
  `python -m graphify update .` (untuk menjaga graph tetap sinkron tanpa biaya token).

Hasil audit cepat via Graphify untuk verifikasi subagent:
1. `MovementInput`:
   - Terbukti hanya terhubung ke `MovementInputEventChannel` dan `IMovementInputSource`.
   - Degree: 8 (zero external incoming references dari roket, gameplay, atau player controller). 100% aman dihapus.
2. `IBoxColorProvider`:
   - Degree: 1 (hanya deklarasi di `IPuzzleVisualInterfaces.cs`, zero implementation di seluruh codebase). 100% aman dihapus.
3. `SwitchPadWire`:
   - Terhubung ke `SwitchPad.cs`, `Door.cs`, dan `SwitchPadWireEditor.cs`.
   - Mengonfirmasi bahwa penggantian refleksi `Door.switchPad` ke `door.SwitchPad` aman dan selaras dengan relasi node `Door`.

Pastikan subagent memanfaatkan `graphify` ini agar proses audit dan verifikasi referensi berlangsung cepat dan tanpa blind spots.
