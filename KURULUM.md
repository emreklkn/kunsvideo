# kunsvideo Kurulum Rehberi

Bu rehber, **kunsvideo** ekran ve kamera kaydediciyi Windows bilgisayarınıza en kolay şekilde kurmanız için hazırlanmıştır. Uygulama **self-contained** (kendi çalışma zamanını içinde barındıran) paket olarak dağıtıldığı için bilgisayara ayrıca .NET veya Visual Studio kurmanız gerekmez.

---

## Sistem Gereksinimleri

- **İşletim Sistemi:** Windows 10 veya Windows 11 (`64-bit / x64`)
- **Ek Yazılım:** Gerekmez (Video kırpma / GIF özelliği için isteğe bağlı `FFmpeg`)
- **İnternet / Hesap:** Kurulum sonrası gerekmez; uygulama tamamen yerelde çalışır.

---

## Kurulum Yöntemleri

Proje klasörünü indirdiyseniz ana dizindeki **`Kurulum.bat`** dosyasına çift tıklayarak doğrudan kurulum yapabilirsiniz (Masaüstü ve Başlat Menüsü kısayollarını otomatik oluşturur).

Alternatif olarak aşağıdaki 3 yöntemden birini seçebilirsiniz:

### 1. Yöntem: Setup Kurucu (`.exe` — En Kolay)

1. [GitHub Releases](https://github.com/emreklkn/kunsvideo/releases/latest) sayfasını açın.
2. **Assets** altından `kunsvideo-*-win-x64-setup.exe` dosyasını indirin.
3. İndirilen dosyaya çift tıklayın (**SmartScreen** uyarısı çıkarsa aşağıdaki [SmartScreen](#windows-smartscreen-uyarısı-nasıl-geçilir) adımına bakın).
4. **Türkçe / English** kurulum dilini seçip **İleri → Kur** adımlarını izleyin.
5. Kurulum tamamlandığında Başlat Menüsü'nden **kunsvideo** uygulamasını başlatabilirsiniz (yönetici izni gerekmez).

---

### 2. Yöntem: Tek Komutla PowerShell Kurulumu

Hiçbir dosya indirmeden kurmak için **PowerShell**'i açın ve şu komutu yapıştırıp **Enter**'a basın:

```powershell
irm https://raw.githubusercontent.com/emreklkn/kunsvideo/main/scripts/install.ps1 | iex
```

Bu komut:
- En güncel sürümü GitHub'dan indirir,
- `%LocalAppData%\Programs\kunsvideo` klasörüne kurar,
- Başlat Menüsü kısayolu oluşturur ve uygulamayı başlatır.

---

### 3. Yöntem: Taşınabilir ZIP (Kurulumsuz)

1. [GitHub Releases](https://github.com/emreklkn/kunsvideo/releases/latest) sayfasından `kunsvideo-*-win-x64-portable.zip` dosyasını indirin.
2. ZIP dosyasını istediğiniz bir klasöre çıkarın (ör. `C:\Programlar\kunsvideo`).
3. Klasör içindeki `kunsvideo.App.exe` dosyasına çift tıklayın.

---

## Sık Karşılaşılan Windows Uyarıları ve Çözümleri

### Windows SmartScreen Uyarısı Nasıl Geçilir?

Açık kaynaklı sürümlerde ücretli kod imzalama sertifikası bulunmadığı için Windows ilk çalıştırmada *"Windows bilgisayarınızı korudu"* uyarısı gösterebilir:

1. Uyarı penceresinde **Ek bilgi** bağlantısına tıklayın.
2. Açılan **Yine de çalıştır** düğmesine basın.
3. Dilerseniz indirdiğiniz dosyanın bütünlüğünü Releases sayfasındaki `SHA256SUMS.txt` ile doğrulayabilirsiniz:
   ```powershell
   Get-FileHash .\kunsvideo-*-win-x64-setup.exe -Algorithm SHA256
   ```

### "Çıktı klasörüne yazma izni engellendi" Hatası (Denetimli Klasör Erişimi)

Bilgisayarınızda **Windows Güvenliği → Fidye yazılımına karşı koruma (Denetimli Klasör Erişimi)** açıksa, `Videolarım` klasörüne yeni uygulamaların yazması engellenir. İki çözümden birini uygulayabilirsiniz:

- **Hızlı Çözüm:** Uygulamada **"Seç..."** düğmesine basıp korumalı olmayan bir klasör seçin (ör. `C:\Users\<KullanıcıAdı>\AppData\Local\kunsvideo\Recordings` veya `C:\kunsvideo`).
- **Videolarım Klasörüne Kaydetmek İçin:**
  1. **Windows Güvenliği** → **Virüs ve tehdit koruması** → **Fidye yazılımı korumasını yönet** bölümünü açın.
  2. **Denetimli klasör erişimi üzerinden bir uygulamaya izin ver** seçeneğine tıklayın.
  3. **+ İzin verilen bir uygulama ekle** → **Son engellenen uygulamalar** (veya **Tüm uygulamalara göz at**) üzerinden `kunsvideo.App.exe` dosyasını ekleyin.

---

## İsteğe Bağlı Özellikler

### Kayıt Sonrası Video Kırpma ve GIF Dışa Aktarma (`FFmpeg`)

Uygulamadaki **Kırp / GIF** özelliğini kullanmak için sistemde `FFmpeg` kurulu olmalıdır. Tek komutla kurmak için PowerShell veya Komut İstemi'nde çalıştırın:

```powershell
winget install Gyan.FFmpeg
```

Kurulumdan sonra uygulamayı yeniden başlatmanız yeterlidir.

### Windows N / KN Sürümleri

Windows'un **N** veya **KN** sürümünü kullanıyorsanız kayıt motorunun çalışması için Microsoft'un ücretsiz **Media Feature Pack** paketini yüklemeniz gerekir:
- **Ayarlar → Sistem → İsteğe bağlı özellikler → Özellik ekle → Media Feature Pack**

---

## Güncelleme ve Kaldırma

- **Güncelleme:** Yeni sürüm Setup `.exe` dosyasını üzerine kurabilir veya tek komutlu PowerShell kurulumunu yeniden çalıştırabilirsiniz (ayarlarınız `%AppData%\kunsvideo\settings.json` içinde korunduğu için silinmez).
- **Kaldırma (Setup sürümü):** Windows **Ayarlar → Uygulamalar → Yüklü uygulamalar** üzerinden **kunsvideo**'yu kaldırın.
- **Kaldırma (PowerShell / Taşınabilir ZIP):** Uygulama klasörünü (`%LocalAppData%\Programs\kunsvideo`) silmeniz yeterlidir. Ayar ve logları da silmek isterseniz `%AppData%\kunsvideo` klasörünü silebilirsiniz.
