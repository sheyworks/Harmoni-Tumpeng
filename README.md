# Harmoni Tumpeng

**Harmoni Tumpeng** adalah game 2D kooperatif untuk dua pemain. Pemain bekerja sama mengarak tumpeng menuju Alun-Alun. Mereka perlu menyelaraskan gerakan, menjaga keseimbangan, mengikuti irama, dan mengatasi tantangan selama perjalanan.

> Status: proyek game yang sedang dikembangkan.

Dokumentasi teknis untuk pengembang tersedia di [README_TEKNIS.md](README_TEKNIS.md).

## Tentang game

Kedua pemain mengendalikan satu tandu bersama. Gerakan yang seirama membantu perjalanan, sedangkan gerakan yang saling berlawanan membuat tumpeng semakin goyah. Pemain berlomba mengumpulkan skor sambil memastikan tumpeng tiba dengan selamat.

### Fitur

- Permainan lokal untuk dua pemain pada satu komputer.
- Perjalanan menuju Alun-Alun dengan tujuan dan batas waktu.
- Mekanika keseimbangan yang dipengaruhi koordinasi pemain.
- Tantangan ritme, QTE, pickup poin, dan kesempatan senggolan.
- Tutorial, hitung mundur, HUD skor dan waktu, serta layar hasil.
- Musik dan efek suara dengan pengaturan volume.

## Kontrol

| Aksi | Pemain 1 | Pemain 2 |
| --- | --- | --- |
| Bergerak dan menekan ritme | `W A S D` | Tombol panah |
| Menjawab QTE | `Spasi` | `E` |
| Senggolan saat kesempatan muncul | `F` | `K` |

Arah gerakan kedua pemain digabung untuk menggerakkan tandu. Usahakan bergerak searah agar keseimbangan tetap terjaga. Ikuti petunjuk di layar untuk tantangan yang sedang aktif.

## Cara bermain

1. Jalankan game dan mulai dari menu utama.
2. Baca tutorial, lalu mulai permainan.
3. Bergerak bersama menuju Alun-Alun dan ikuti not ritme pada waktunya.
4. Jawab QTE sebelum waktunya habis. QTE tertentu ditandai sebagai *Critical Beat* dan kegagalannya dapat langsung merobohkan tumpeng.
5. Ambil pickup untuk memperoleh poin. Pickup juga menambah beban dan membuat keseimbangan lebih sensitif.
6. Tumpeng harus mencapai garis finis sebelum waktu habis. Lima kesalahan biasa juga mengakhiri sesi.

Permainan dimenangkan ketika tandu mencapai garis finis. Jika permainan berakhir dengan kemenangan, status menang/kalah tiap pemain ditentukan dari skor masing-masing.

## Menjalankan proyek
Proyek dibuat dengan **Unity 6 (6000.0.83f1)**. Untuk menjalankannya dari Unity Editor:

1. Buka proyek melalui Unity Hub menggunakan versi Editor tersebut.
2. Buka `Assets/Scenes/MainMenu.unity`.
3. Tekan **Play**.

Kedua scene permainan yang tercantum dalam Build Settings adalah `MainMenu` dan `SampleScene`.

## Menjalankan proyek instant
Mainkan game di situs itch.io berikut 
https://sheyworks.itch.io/tumpeng-harmoni

## Teknologi dan aset

- Unity 6 dan Universal Render Pipeline (URP)
- Unity Input System
- uGUI dan TextMesh Pro
- Musik, efek suara, ilustrasi lingkungan, karakter, serta aset UI di folder `Assets/`

## Kontribusi

Kontribusi dan masukan dipersilakan. Untuk perubahan gameplay, jelaskan perubahan kontrol atau aturan yang berdampak pada pemain. Sertakan langkah reproduksi jika melaporkan bug.

## Lisensi

Belum ada informasi lisensi proyek yang tercantum. Jangan menganggap aset atau kode proyek ini bebas digunakan kembali sebelum lisensinya ditetapkan.
