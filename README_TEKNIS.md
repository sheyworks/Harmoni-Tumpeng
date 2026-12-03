# Dokumentasi Teknis — Harmoni Tumpeng

Dokumen ini menjelaskan struktur Unity, komponen gameplay, alur sesi, serta konfigurasi proyek untuk pengembang.

## Ringkasan proyek

- **Engine:** Unity 6 `6000.0.83f1`
- **Render pipeline:** Universal Render Pipeline 17.0.4
- **Input:** Input System 1.19.0 (skrip juga memiliki fallback input lama melalui conditional compilation)
- **UI:** uGUI; beberapa komponen menggunakan `UnityEngine.UI.Text`
- **Platform gameplay:** dua pemain lokal berbagi keyboard
- **Entry scene:** `Assets/Scenes/MainMenu.unity`
- **Scene permainan:** `Assets/Scenes/SampleScene.unity`

Kedua scene tersebut aktif pada `ProjectSettings/EditorBuildSettings.asset`.

## Struktur direktori

```text
Assets/
├── Audio/          Musik dan efek suara
├── Font/           Berkas font
├── Input/          Input actions
├── Scenes/         MainMenu dan SampleScene
├── Script/         Logika gameplay dan UI
├── Settings/       Konfigurasi URP
├── TextMesh Pro/   Aset pendukung TextMesh Pro
└── Visual-Fix/     Aset lingkungan dan UI
Packages/           Manifest dan lockfile paket Unity
ProjectSettings/    Konfigurasi editor dan build
```

## Arsitektur skrip

| Skrip | Tanggung jawab |
| --- | --- |
| `MainMenuController` | Navigasi menu utama, panel pengaturan, mulai permainan, dan keluar. |
| `PreGameFlowController` | Tutorial, slide tutorial, hitung mundur, dan pengaktifan gameplay setelah countdown. |
| `PlayersController` | Menggabungkan input dua pemain untuk menggerakkan tandu, menghitung ketidaksepakatan arah, memperbarui keseimbangan dan goyangan tumpeng, serta memproses jatuh. |
| `GameSessionManager` | Skor, timer, progress, lima bar kesalahan, sensitivitas beban, pemicu finis, kondisi menang/kalah, dan tombol hasil. |
| `RhythmTrackController` | Membuat not ritme berdasarkan `AudioSettings.dspTime`, menilai input, memberi skor, meningkatkan gerak, dan mendaftarkan miss. |
| `QteAndCompetitiveController` | QTE biasa/kritis, senggolan untuk mencuri skor, serta pickup pinggir jalan. |
| `EndingPointTrigger` | Mengubah kontak pemain yang masih aktif dan tidak jatuh dengan trigger finis menjadi kemenangan. |
| `BalanceBarUI` | Menampilkan nilai keseimbangan dan tingkat risiko pada HUD. |
| `AudioManager` | Audio persisten antarscene, musik, efek suara, dan penyimpanan volume dengan `PlayerPrefs`. |
| `AudioSettingsUI` | Menghubungkan slider volume UI ke `AudioManager` dan memutar pratinjau efek suara. |
| `TumpengCameraFollow` | Mengikuti objek `Tumpengs` dengan pergerakan kamera yang diperhalus. |
| `RuntimeShapeSprite` | Membuat sprite lingkaran/kotak sederhana saat runtime untuk kebutuhan bentuk placeholder. |

Beberapa komponen dipasang secara otomatis pada `AfterSceneLoad`: `PlayersController` mencari objek bernama `Tumpengs`, `TumpengCameraFollow` dipasang ke kamera utama, dan `AudioManager` membuat instance persisten jika belum ada. `GameSessionManager` juga memastikan trigger finis tersedia.

## Alur sesi

1. `MainMenu` membuka permainan dan pengaturan.
2. Di `SampleScene`, tutorial dan countdown menahan gameplay.
3. Setelah countdown, `PlayersController` mengaktifkan gerakan dan keseimbangan.
4. `RhythmTrackController` menjadwalkan not terhadap waktu DSP audio.
5. `QteAndCompetitiveController` menjalankan event berkala dan memeriksa pickup.
6. `GameSessionManager` memperbarui timer, skor, progress, serta bar kesalahan.
7. Finis memanggil `TriggerWin`; timeout, jatuh, atau lima kesalahan mengakhiri sesi melalui `TriggerLose`.
8. Panel hasil menampilkan skor dan tombol replay/menu.

## Kontrol yang diterapkan

| Fitur | Pemain 1 | Pemain 2 |
| --- | --- | --- |
| Input gerak | `W`, `A`, `S`, `D` | Panah atas, bawah, kiri, kanan |
| Input not ritme | Tombol arah `W/A/S/D` | Tombol panah |
| QTE | Spasi | `E` |
| Senggolan | `F` | `K` |

Gerak tandu dihitung dari rata-rata vektor input kedua pemain. Besarnya perbedaan input menambah nilai ketidakseimbangan; jika pemain searah, keseimbangan pulih perlahan. Nilai keseimbangan dijepit pada rentang `-1..1`, dan mencapai batas memulai animasi jatuh.

## Aturan dan konfigurasi gameplay

Nilai yang dapat diatur melalui Inspector antara lain durasi sesi, garis finis, kecepatan gerak, percepatan, laju penumpukan/pemulihan keseimbangan, durasi jatuh, interval QTE dan senggolan, serta parameter timing ritme.

Default durasi sesi pada `GameSessionManager` adalah 90 detik. Maksimum kesalahan biasa adalah lima. Kesalahan fatal (kegagalan *Critical Beat*) langsung mengisi bar kesalahan penuh dan memicu jatuh/kalah. Pickup memberi 150 poin dan menambah pengali beban; pengali dibatasi maksimum 2.5. Nilai rinci lainnya mengikuti serialisasi komponen pada scene.

Not ritme memakai waktu DSP untuk menjaga timing. Tempo dan durasi perjalanan not berubah menurut fase yang berganti kira-kira setiap 10 detik. Tekan tombol pemain ketika not mendekati target; not yang melewati jendela penilaian dicatat sebagai miss.

## Audio

`AudioManager` menyimpan volume musik dan SFX di `PlayerPrefs` menggunakan kunci `audio.musicVolume` dan `audio.sfxVolume`. Musik diputar looping lewat `AudioSource` persisten. Pemanggil SFX menggunakan `PlayOneShot` dengan skala volume opsional.

## Pengaturan dan pemeriksaan saat pengembangan

- Pastikan Unity Editor menggunakan versi yang tercatat di `ProjectSettings/ProjectVersion.txt`.
- Pastikan paket tetap dikelola oleh `Packages/manifest.json` dan `Packages/packages-lock.json`.
- Saat menata ulang objek carrier, pertahankan nama dan hierarki yang dicari `PlayersController`: `Tumpengs`, `p1-back_0`, `p2-back_0`, `tumpeng-tandu`, dan `Tumpeng_0` di dalam tandu (atau lokasi fallback yang didukung skrip).
- Pastikan referensi UI, sprite, audio clip, serta tombol pada Inspector scene tetap terhubung.
- Pastikan collider objek carrier dan trigger garis finis memungkinkan event `OnTriggerEnter2D` berjalan.
- Scene untuk build harus tetap aktif di Build Settings.

## Catatan rilis dan kontribusi

Sebelum rilis, tentukan platform build, versi rilis, cara distribusi, dan lisensi untuk kode maupun aset. Aset audio dan visual di proyek tidak memiliki lisensi penggunaan ulang yang dijelaskan dalam dokumentasi ini; periksa hak penggunaannya sebelum redistribusi.
