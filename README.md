# kunsvideo

[![CI & Release](https://github.com/emreklkn/kunsvideo/actions/workflows/ci-release.yml/badge.svg)](https://github.com/emreklkn/kunsvideo/actions/workflows/ci-release.yml)
[![Latest Release](https://img.shields.io/github/v/release/emreklkn/kunsvideo?label=Release)](https://github.com/emreklkn/kunsvideo/releases/latest)
[![License: GPL v3](https://img.shields.io/badge/License-GPLv3-blue.svg)](LICENSE)
![Platform](https://img.shields.io/badge/Windows-10%2F11%20x64-0078D6)

Windows için sade, açık kaynaklı, **telemetri içermeyen ve her şeyi yerelde tutan** ekran ve kamera kaydedici.

---

## Hızlı Kurulum (Kullanıcılar İçin)

Hiçbir ek SDK veya .NET kurulumu gerekmez. Ayrıntılı adım adım kurulum, SmartScreen ve izin çözümleri için **[KURULUM.md](KURULUM.md)** rehberine bakabilirsiniz. Aşağıdaki 3 yoldan birini seçebilirsiniz:

### 1. Setup Kurucu (`setup.exe` — En Kolay / Önerilen)
1. [Releases sayfasından](https://github.com/emreklkn/kunsvideo/releases/latest) **Assets** altındaki `kunsvideo-*-win-x64-setup.exe` dosyasını indirin.
2. Çift tıklayıp **İleri → Kur** adımlarını izleyin (Başlat Menüsü ve Masaüstü kısayolu oluşturulur).

### 2. Ana Dizindeki `Kurulum.bat` (Depoyu İndirenler İçin)
Depoyu ZIP veya `git clone` ile indirdiyseniz ana dizindeki **[Kurulum.bat](Kurulum.bat)** dosyasına çift tıklamanız yeterlidir. Otomatik olarak kurulumu yapar, Masaüstü + Başlat Menüsü kısayollarını ekler (bilgisayarda .NET SDK yoksa en güncel sürümü GitHub Releases'tan indirir).

### 3. Tek Komutla PowerShell Kurulumu (Yönetici İzni Gerekmez)
PowerShell'i açıp şu komutu yapıştırın; en güncel sürümü indirip `%LocalAppData%\Programs\kunsvideo` klasörüne kurar, Masaüstü ve Başlat Menüsü kısayollarını ekler:

```powershell
irm https://raw.githubusercontent.com/emreklkn/kunsvideo/main/scripts/install.ps1 | iex
```

### 4. Taşınabilir ZIP (Kurulumsuz)
[Releases sayfasından](https://github.com/emreklkn/kunsvideo/releases/latest) `kunsvideo-*-win-x64-portable.zip` dosyasını indirip klasöre çıkarın ve `kunsvideo.App.exe` dosyasını çalıştırın.

---

## Özellikler (`v1.1.1`)

- **Çoklu Kaynak Yakalama:** Tüm monitörler arasında seçim, tek pencere kaydı veya sürükleyerek seçilen DPI uyumlu ekran bölgesi
- **Kamera (Webcam Overlay):** Selfie kamerasını ekran kaydının seçili köşesine ekleme (`240 / 320 / 420 px`)
- **Video & Kodlama:** `24 / 30 / 60 FPS`, `4000–16000 kbps`, `H.264` ve `HEVC`, donanım kodlaması (GPU), imleç göster/gizle
- **Ses ve Netlik:** Sistem sesi (loopback) + mikrofon, ayrı ses seviyesi kaydırıcıları, `192 kbps` AAC, mono çıkış seçeneği ve canlı mikrofon seviye ölçeri
- **Kullanım Deneyimi:** 3-2-1 geri sayım (`ESC` ile iptal), canlı süre sayacı, sistem tepsisi (tray), Karanlık/Aydınlık tema, TR/EN dil desteği
- **Gelişmiş Araçlar:** Zamanlanmış başlangıç (`SS:dd`) + otomatik durdurma (dk), FFmpeg ile kayıt sonrası MP4 kırpma ve GIF dışa aktarma
- **Tamamen Yerel:** Ayarlar `%AppData%\kunsvideo\settings.json`, günlükler `%AppData%\kunsvideo\logs\` altında saklanır; dış sunuculara veri gönderilmez.

### Global Kısayollar

| Kısayol | İşlev |
| :--- | :--- |
| `Ctrl + Shift + R` | Kaydı Başlat / Durdur |
| `Ctrl + Shift + P` | Kaydı Duraklat / Devam Et |

---

## Önemli Windows Notları

- **SmartScreen Uyarısı:** Açık kaynaklı derlemeler kod imzası sertifikası içermediği için Windows SmartScreen uyarısı gösterebilir (`Ek bilgi` → `Yine de çalıştır`). İndirilen dosyaları `SHA256SUMS.txt` ile doğrulayabilirsiniz.
- **Denetimli Klasör Erişimi (Controlled Folder Access):** Windows Güvenliği'nde fidye yazılımı koruması açıksa imzasız uygulamanın `Videolarım` klasörüne yazması engellenebilir. Uygulamada başka bir klasör (ör. `%LocalAppData%\kunsvideo\Recordings`) seçebilir veya **Windows Güvenliği → Fidye yazılımı korumasını yönet → Denetimli klasör erişimi üzerinden bir uygulamaya izin ver** bölümünden `kunsvideo.App.exe`'ye izin verebilirsiniz.
- **Windows N/KN Sürümleri:** Kayıt motoru için Windows **Media Feature Pack** gereklidir (eksikse uygulama açılışta uyarır).
- **Kırpma / GIF Özelliği:** Opsiyonel olarak sistemde `ffmpeg` gerektirir (`winget install Gyan.FFmpeg`).

---

## Geliştiriciler İçin

### Gereksinimler
- Windows 10 veya Windows 11 (`x64`)
- [.NET 9 SDK](https://dotnet.microsoft.com/download)
- Setup kurucusu derlemek için (isteğe bağlı): [Inno Setup 6](https://jrsoftware.org/isinfo.php)

### Derleme, Test ve Çalıştırma

```powershell
dotnet restore kunsvideo.sln -p:Platform=x64
dotnet build kunsvideo.sln -c Debug -p:Platform=x64 --no-restore
dotnet test kunsvideo.sln -c Debug -p:Platform=x64 --no-build
dotnet run --project src/kunsvideo.App -p:Platform=x64
```

### Yerel Paketleme

```powershell
.\scripts\publish.ps1 -Version 1.1.0
```

---

## Lisans ve Telif Hakkı

Copyright (C) 2026 **emreklkn**

Bu proje **[GNU General Public License v3.0 (GPL-3.0)](LICENSE)** altında lisanslanmıştır:
- Kodu inceleyebilir, kullanabilir ve çatallayabilirsiniz; ancak değiştirilen veya dağıtılan tüm türev çalışmalar da **GPL-3.0 açık kaynak** olarak yayınlanmak ve **orijinal telif/lisans bildirimini korumak** zorundadır (kod alınıp kapalı kaynak ticari ürüne dönüştürülemez).
- Üçüncü parti kütüphanelerin lisans bildirimleri için [THIRD-PARTY-NOTICES.md](THIRD-PARTY-NOTICES.md) dosyasına bakın.
