using System.Text.Json;

namespace ImageRipplePlugin.Services;

public sealed class ImageRippleSettingsStore
{
    private readonly string _configFolder;
    private readonly string _settingsFile;

    public string? ImagePath { get; private set; }

    public ImageRippleSettingsStore(string configFolder)
    {
        _configFolder = configFolder;
        Directory.CreateDirectory(_configFolder);
        _settingsFile = Path.Combine(_configFolder, "settings.json");
        Load();
    }

    public void SetImage(string sourcePath)
    {
        var extension = Path.GetExtension(sourcePath).ToLowerInvariant();
        if (extension is not (".png" or ".jpg" or ".jpeg" or ".webp" or ".bmp"))
            throw new InvalidOperationException("仅支持 PNG、JPG、WEBP 和 BMP 图片。");

        var destination = Path.Combine(_configFolder, "reminder-image" + extension);
        File.Copy(sourcePath, destination, true);
        foreach (var old in Directory.EnumerateFiles(_configFolder, "reminder-image.*"))
        {
            if (!string.Equals(old, destination, StringComparison.OrdinalIgnoreCase))
                File.Delete(old);
        }
        ImagePath = destination;
        Save();
    }

    public void ClearImage()
    {
        ImagePath = null;
        foreach (var old in Directory.EnumerateFiles(_configFolder, "reminder-image.*"))
            File.Delete(old);
        Save();
    }

    private void Load()
    {
        try
        {
            if (!File.Exists(_settingsFile)) return;
            var model = JsonSerializer.Deserialize<SettingsModel>(File.ReadAllText(_settingsFile));
            if (model?.ImagePath is { } path && File.Exists(path))
                ImagePath = path;
        }
        catch
        {
            ImagePath = null;
        }
    }

    private void Save()
    {
        var model = new SettingsModel { ImagePath = ImagePath };
        File.WriteAllText(_settingsFile, JsonSerializer.Serialize(model, new JsonSerializerOptions { WriteIndented = true }));
    }

    private sealed class SettingsModel
    {
        public string? ImagePath { get; set; }
    }
}

public static class ImageRippleRuntime
{
    public static ImageRippleSettingsStore? Settings { get; set; }
}