# Laporan Progress UTS
## Pengembangan Board Game 3D Exit Strategy

## 1. Sistem Kamera (`BoardCamera.cs`)

Kamera sudah memiliki kontrol penuh untuk memantau papan permainan 7×7 secara top-down.

### Fitur Utama

**Camera Zooming**
Zoom menggunakan Scroll Mouse yang secara otomatis menyesuaikan ketinggian (Y) dan kemiringan (Z) agar titik fokus tetap di tengah layar.

**Free Panning**
Pergerakan kamera menggunakan tombol WASD (atau Arrow Keys) untuk menggeser pandangan secara bebas tanpa merusak rotasi kamera.

## 2. Pembangkitan Papan (`BoardManager.cs`)

Sistem grid yang menjadi fondasi utama permainan.

### Fitur Utama

**Grid 7×7**
Menghasilkan koordinat dari A1 hingga G7 secara otomatis.

**Special Tiles**
Identifikasi otomatis untuk:
- Exit Tile: `D4`
- Obstacle Tiles: `A4`, `G4`

**World Mapping**
Konversi koordinat grid `(0,0)` menjadi posisi 3D dunia nyata berdasarkan ukuran tile (contoh: 1.1 unit).

## 3. Optimasi Environment (Graphics & Performance)

Perbaikan performa agar game berjalan lancar meski banyak objek dekorasi.

### Fitur Utama

**GPU Instancing**
Mengurangi beban CPU dengan menggabungkan ribuan objek (rumput, pohon, batu) yang menggunakan material `colormap` menjadi satu kali proses gambar (Draw Call).

**Static Batching**
Menandai objek lingkungan sebagai *Static* sehingga Unity tidak perlu menghitung ulang posisinya setiap frame.

**Draw Call Reduction**
Berhasil memangkas ribuan Draw Calls menjadi ratusan saja, meningkatkan FPS secara signifikan.

## 🚀 Step-by-Step yang Sudah Dilakukan

| No | Langkah | Deskripsi |
|----|---------|-----------|
| 1 | **Scene Setup** | Membuat objek dasar `GameBoard`, `GameController`, dan `Canvas` |
| 2 | **Environment Building** | Menyusun dekorasi luar papan (terrain) dan merapikannya ke dalam folder `Grid > Floor` |
| 3 | **Prefab Assembly** | Membuat prefab `RedMover` dan `BlueMover` lengkap dengan model 3D, script `MoverPiece`, dan `Box Collider` |
| 4 | **Optimization Bake** | Mengaktifkan *Static flags* pada objek dekorasi dan mencentang *Enable GPU Instancing* pada material |

*Laporan ini mencakup progres pengembangan hingga batas pengumpulan UTS.*
