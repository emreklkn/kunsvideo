# kunsvideo'ya Katkıda Bulunma

Katkılarınız için teşekkürler!

## Geliştirme Ortamı

- Windows 10 veya Windows 11 (`x64`)
- .NET 9 SDK
- Visual Studio 2022, JetBrains Rider veya VS Code

## Derleme ve Test

`ScreenRecorderLib` yerel `x64` ikili dosyaları kullandığı için tüm komutlarda `-p:Platform=x64` verilmelidir:

```powershell
dotnet restore kunsvideo.sln -p:Platform=x64
dotnet build kunsvideo.sln -c Debug -p:Platform=x64 --no-restore
dotnet test kunsvideo.sln -c Debug -p:Platform=x64 --no-build
```

## Pull Request Kuralları

1. Yeni işlevler için `kunsvideo.Tests` altında birim testi ekleyin.
2. `kunsvideo.Core` içinde arayüz/kayıt motoru soyutlamasını (`IRecorderService`) koruyun; doğrudan WPF bağımlılığı eklemeyin.
3. Mevcut yorumları ve kod stilini koruyun; tüm testlerin yeşil olduğundan emin olun.
4. Küçük, odaklı commit'ler ve anlaşılır bir PR açıklaması yazın.
