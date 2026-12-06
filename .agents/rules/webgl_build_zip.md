---
trigger: always_on
---

# WebGL Build & ZIP Packaging Rule (itch.io / Linux Web Server)

- **WAJIB BACA SEBELUM BUILD / COMPRESS WEBGL:** Setiap kali melakukan build WebGL atau membuat arsip `.zip` untuk portal web (seperti itch.io), aturan ini harus dipatuhi tanpa pengecualian.
- **DILARANG** menggunakan `Compress-Archive` bawaan Windows PowerShell 5.1 secara langsung untuk membungkus folder `Build/WebGL`, karena `Compress-Archive` menulis path entri di dalam `.zip` menggunakan backslash Windows (`Build\WebGL.loader.js`). Di server Linux itch.io, backslash dianggap bagian dari nama file literal di root (bukan direktori `Build/`), sehingga `index.html` mengalami error **404 Not Found** pada `Build/WebGL.loader.js` dan game macet (stuck) di layar `Loading...`.
- **WAJIB** menggunakan pemisah path **forward slash (`/`)** standar POSIX pada seluruh entri di dalam `.zip`:
  - `index.html` (di root `.zip`)
  - `Build/WebGL.data`
  - `Build/WebGL.framework.js`
  - `Build/WebGL.loader.js`
  - `Build/WebGL.wasm`
- Gunakan `[System.IO.Compression.ZipFile]` dengan nama entri eksplisit `"Build/" + $_.Name` (forward slash `/`), lalu **selalu verifikasi** isi `.zip` dengan memeriksa `Entries.FullName` agar dipastikan menggunakan `/` sebelum menyerahkan hasil ke pengguna.
