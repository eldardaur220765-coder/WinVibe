namespace WinVibe.Models;

public sealed class AppSettings
{
    public bool SnowEnabled { get; set; }
    public bool BulldozerEnabled { get; set; } = true;
    public int SnowIntensity { get; set; } = 45;
}