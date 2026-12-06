# Değişiklik Günlüğü (Changelog)

Bu proje [Semantic Versioning (SemVer)](https://semver.org/) kullanır.

## [1.1.1] - 2026-12-06

### Değişiklikler
- Ekran üzeri çizim aracı kaldırılarak arayüz sadeleştirildi.
- Ana dizine tek tıkla kurulum yapan `Kurulum.bat` eklendi; `install.ps1` artık Masaüstü kısayolu da oluşturuyor.

## [1.1.0] - 2026-12-06

### Eklenenler (Faz 9)
- **Kayıt Sonrası Video Kırpma & GIF Çıktısı:** FFmpeg tabanlı `FfmpegMediaPostProcessor` ve `PostProcessWindow` ile kaydedilen MP4 dosyalarını süre aralığına göre kırpma ve `palettegen/paletteuse` ile optimize edilmiş GIF üretimi.
- **Zamanlanmış Kayıt & Otomatik Durdurma:** `SS:dd` formatında planlı başlangıç saati ve dakika bazlı otomatik durdurma süresi.

## [1.0.0] - 2026-12-06

### Eklenenler
- **Kayıt Kaynakları:** Çoklu monitör seçimi, tek pencere yakalama, sürükleyerek seçilen DPI uyumlu bölge overlay'i.
- **Webcam Overlay:** Kamera seçimi, 4 köşe konumu ve boyut (`240 / 320 / 420 px`) ile resim içinde resim desteği.
- **Video & Kodlama:** FPS (`24 / 30 / 60`), Bitrate (`4000–16000 kbps`), `H.264` ve `HEVC` kodek seçimi, donanım kodlaması (GPU) ve imleç göster/gizle.
- **Ses & Kalite:** Sistem sesi (loopback) ve mikrofon kaydı, ayrı ses seviyesi kaydırıcıları, `192 kbps` AAC, mono çıkış seçeneği ve canlı mikrofon seviye ölçeri (VU meter).
- **Kullanım Deneyimi:** 3-2-1 geri sayım, canlı kayıt süresi sayacı, sistem tepsisi (tray), global kısayollar (`Ctrl+Shift+R`, `Ctrl+Shift+P`), kayıt sonrası "Oynat / Klasörde Göster", son 10 kayıt listesi, Karanlık/Aydınlık tema ve TR/EN dil desteği.
- **Sağlamlık & Dağıtım:** Yazma izni ve disk alanı (<100 MB otomatik durdurma) kontrolleri, Media Feature Pack uyarısı, self-contained `win-x64` publish betiği, Inno Setup kurucusu ve GitHub Actions CI/Release akışı.
