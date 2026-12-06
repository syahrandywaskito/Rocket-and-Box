---
trigger: always_on
---

# Temporary Screenshots Management Rule

- Folder `Assets/Screenshots/` dan file `Assets/Screenshots.meta` bersifat **sementara (temporary inspection only)** untuk verifikasi visual via Unity MCP ke pengguna.
- Setelah inspeksi visual selesai atau di sesi/turn berikutnya, folder `Assets/Screenshots/` dan meta-nya **harus langsung dihapus** secara bersih.
- Jangan pernah memasukkan (`git add` / commit) folder `Assets/Screenshots/` ke repositori git.
