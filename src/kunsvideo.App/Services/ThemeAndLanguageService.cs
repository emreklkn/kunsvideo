using System.Windows;
using kunsvideo.Core.Models;

namespace kunsvideo.App.Services;

/// <summary>
/// Manages runtime theme (Light/Dark) and language (TR/EN) resource dictionaries.
/// </summary>
public static class ThemeAndLanguageService
{
    private const string ThemePathPrefix = "Resources/Themes/";
    private const string StringsPathPrefix = "Resources/Strings/";

    public static void ApplyTheme(AppTheme theme)
    {
        var app = Application.Current;
        if (app is null)
        {
            return;
        }

        var uri = theme == AppTheme.Dark
            ? new Uri("Resources/Themes/DarkTheme.xaml", UriKind.Relative)
            : new Uri("Resources/Themes/LightTheme.xaml", UriKind.Relative);

        ReplaceDictionary(app.Resources.MergedDictionaries, ThemePathPrefix, uri);
    }

    public static void ApplyLanguage(AppLanguage language)
    {
        var app = Application.Current;
        if (app is null)
        {
            return;
        }

        var uri = language == AppLanguage.En
            ? new Uri("Resources/Strings/Strings.en.xaml", UriKind.Relative)
            : new Uri("Resources/Strings/Strings.tr.xaml", UriKind.Relative);

        ReplaceDictionary(app.Resources.MergedDictionaries, StringsPathPrefix, uri);
    }

    public static string GetStatusText(AppLanguage language, RecordingState state) => (language, state) switch
    {
        (AppLanguage.En, RecordingState.Idle) => "Ready",
        (AppLanguage.En, RecordingState.Recording) => "Recording...",
        (AppLanguage.En, RecordingState.Paused) => "Paused",
        (AppLanguage.En, RecordingState.Finishing) => "Finishing...",
        (_, RecordingState.Idle) => "Hazır",
        (_, RecordingState.Recording) => "Kaydediliyor...",
        (_, RecordingState.Paused) => "Duraklatıldı",
        (_, RecordingState.Finishing) => "Sonlandırılıyor...",
        _ => "Hazır"
    };

    public static string GetPauseResumeText(AppLanguage language, RecordingState state) =>
        (language, state == RecordingState.Paused) switch
        {
            (AppLanguage.En, true) => "Resume",
            (AppLanguage.En, false) => "Pause",
            (_, true) => "Devam Et",
            (_, false) => "Duraklat"
        };

    public static string GetNoRegionText(AppLanguage language) =>
        language == AppLanguage.En ? "No region selected yet" : "Bölge henüz seçilmedi";

    public static string GetValidationMessage(AppLanguage language, string key) => (language, key) switch
    {
        (AppLanguage.En, "OutputFolder") => "Please select a valid output folder.",
        (AppLanguage.En, "Window") => "Please select a window to record.",
        (AppLanguage.En, "Region") => "Please select a region using 'Select Region...'.",
        (AppLanguage.En, "Camera") => "No webcam device found.",
        (AppLanguage.En, "MediaFeaturePack") => "Windows Media Foundation is missing. On Windows N/KN editions, please install the Media Feature Pack.",
        (AppLanguage.En, "LowDiskSpace") => "Recording stopped automatically because free disk space dropped below 100 MB.",
        (AppLanguage.En, "ScheduleFormat") => "Enter scheduled start time in HH:mm format (e.g. 14:30).",
        (AppLanguage.En, "UnexpectedError") => "An unexpected error occurred during recording.",
        (_, "OutputFolder") => "Lütfen geçerli bir çıktı klasörü seçin.",
        (_, "Window") => "Lütfen kaydedilecek bir pencere seçin.",
        (_, "Region") => "Lütfen 'Bölge Seç...' ile kaydedilecek alanı seçin.",
        (_, "Camera") => "Kullanılabilir bir kamera cihazı bulunamadı.",
        (_, "MediaFeaturePack") => "Windows Media Foundation bileşenleri eksik. Windows N/KN sürümünde 'Media Feature Pack' yüklemeniz gerekir.",
        (_, "LowDiskSpace") => "Boş disk alanı 100 MB altına düştüğü için kayıt güvenli şekilde durduruldu.",
        (_, "ScheduleFormat") => "Planlı başlangıç saatini SS:dd biçiminde girin (ör. 14:30).",
        (_, "UnexpectedError") => "Kayıt sırasında beklenmeyen bir hata oluştu.",
        _ => key
    };

    private static void ReplaceDictionary(
        ICollection<ResourceDictionary> dictionaries,
        string prefix,
        Uri newSource)
    {
        var existing = dictionaries.FirstOrDefault(d =>
            d.Source is not null &&
            d.Source.OriginalString.Contains(prefix, StringComparison.OrdinalIgnoreCase));

        if (existing is not null)
        {
            dictionaries.Remove(existing);
        }

        dictionaries.Add(new ResourceDictionary { Source = newSource });
    }
}
