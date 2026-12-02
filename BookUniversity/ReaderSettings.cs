using System;
using System.Collections.Generic;
using System.IO;
using System.Text.Json;

namespace BookUniversity;

internal sealed class ReaderSettings
{
    private sealed class Data
    {
        public AppTheme Theme { get; set; } = AppTheme.Night;
        public int Brightness { get; set; } = 100;
        public bool KeepScreenOn { get; set; }
        public Dictionary<string, bool> Invert { get; set; } = new();
    }

    private readonly string _file;
    private Data _d = new();

    public ReaderSettings(string path)
    {
        _file = path;
        try
        {
            if (File.Exists(_file))
                _d = JsonSerializer.Deserialize<Data>(File.ReadAllText(_file)) ?? new Data();
        }
        catch (Exception)
        {
            _d = new Data();
        }
        _d.Invert ??= new();
        _d.Brightness = Math.Clamp(_d.Brightness, 20, 100);
    }

    public static ReaderSettings Default() => new(Path.Combine(
        Environment.GetFolderPath(Environment.SpecialFolder.ApplicationData), "BookUniversity", "reader-settings.json"));

    public AppTheme Theme { get => _d.Theme; set => _d.Theme = value; }
    public int Brightness { get => _d.Brightness; set => _d.Brightness = Math.Clamp(value, 20, 100); }
    public bool KeepScreenOn { get => _d.KeepScreenOn; set => _d.KeepScreenOn = value; }

    public bool GetInvert(string bookId) => _d.Invert.TryGetValue(bookId, out var v) && v;
    public void SetInvert(string bookId, bool value) => _d.Invert[bookId] = value;

    public void Save()
    {
        try
        {
            Directory.CreateDirectory(Path.GetDirectoryName(_file)!);
            File.WriteAllText(_file, JsonSerializer.Serialize(_d));
        }
        catch (Exception) { }
    }
}
