using System.Windows;
using System.Windows.Controls;
using System.Windows.Media;
using WinVibe.Effects;
using WinVibe.Models;
using WinVibe.Services;

namespace WinVibe;

public partial class MainWindow : Window
{
    private readonly AppSettings _settings;
    private DesktopOverlayWindow? _overlay;
    private bool _loading;

    public MainWindow()
    {
        InitializeComponent();

        _settings = SettingsStore.Load();
        _loading = true;
        SnowEnabledCheckBox.IsChecked = _settings.SnowEnabled;
        BulldozerCheckBox.IsChecked = _settings.BulldozerEnabled;
        IntensitySlider.Value = Math.Clamp(_settings.SnowIntensity, 5, 100);
        IntensityValue.Text = $"{(int)IntensitySlider.Value}%";
        _loading = false;

        if (_settings.SnowEnabled)
            StartOverlay();
    }

    private void Navigation_Click(object sender, RoutedEventArgs e)
    {
        if (sender is not Button button || button.Tag is not string page)
            return;

        OverviewPage.Visibility = page == "Overview" ? Visibility.Visible : Visibility.Collapsed;
        SnowPage.Visibility = page == "Snow" ? Visibility.Visible : Visibility.Collapsed;
        WindowsPage.Visibility = page == "Windows" ? Visibility.Visible : Visibility.Collapsed;
        CursorPage.Visibility = page == "Cursor" ? Visibility.Visible : Visibility.Collapsed;
        SettingsPage.Visibility = page == "Settings" ? Visibility.Visible : Visibility.Collapsed;

        PageTitle.Text = page switch
        {
            "Overview" => "Обзор",
            "Snow" => "Снег и эффекты",
            "Windows" => "Прозрачность окон",
            "Cursor" => "Курсоры",
            "Settings" => "Настройки",
            _ => "WinVibe"
        };

        PageSubtitle.Text = page switch
        {
            "Overview" => "Управляй внешним видом Windows 11",
            "Snow" => "Настрой снегопад и автоматическую уборку",
            "Windows" => "Стекло, прозрачность и размытие",
            "Cursor" => "Наборы и оформление указателя",
            "Settings" => "Локальные параметры приложения",
            _ => string.Empty
        };

        foreach (var nav in new[] { OverviewNav, SnowNav, WindowsNav, CursorNav, SettingsNav })
        {
            var selected = Equals(nav.Tag, page);
            nav.Background = selected ? new SolidColorBrush(Color.FromRgb(38, 54, 75)) : Brushes.Transparent;
            nav.Foreground = selected ? Brushes.White : new SolidColorBrush(Color.FromRgb(207, 216, 230));
        }
    }

    private void OpenSnow_Click(object sender, RoutedEventArgs e) => ShowPage("Snow");

    private void ShowPage(string page)
    {
        var button = page switch
        {
            "Snow" => SnowNav,
            "Windows" => WindowsNav,
            "Cursor" => CursorNav,
            "Settings" => SettingsNav,
            _ => OverviewNav
        };
        Navigation_Click(button, new RoutedEventArgs());
    }

    private void SnowOptions_Changed(object sender, RoutedEventArgs e)
    {
        if (_loading)
            return;

        _settings.SnowEnabled = SnowEnabledCheckBox.IsChecked == true;
        _settings.BulldozerEnabled = BulldozerCheckBox.IsChecked == true;
        SaveSettings();

        if (_settings.SnowEnabled)
            StartOverlay();
        else
            StopOverlay();
    }

    private void IntensitySlider_Changed(object sender, RoutedPropertyChangedEventArgs<double> e)
    {
        if (IntensityValue is null || IntensitySlider is null)
            return;

        var value = (int)Math.Round(IntensitySlider.Value);
        IntensityValue.Text = $"{value}%";

        if (_loading)
            return;

        _settings.SnowIntensity = value;
        SaveSettings();
        _overlay?.UpdateOptions(_settings.SnowIntensity, _settings.BulldozerEnabled);
    }

    private void StartSnow_Click(object sender, RoutedEventArgs e)
    {
        SnowEnabledCheckBox.IsChecked = true;
        _settings.SnowEnabled = true;
        _settings.BulldozerEnabled = BulldozerCheckBox.IsChecked == true;
        _settings.SnowIntensity = (int)Math.Round(IntensitySlider.Value);
        SaveSettings();
        StartOverlay();
    }

    private void StopSnow_Click(object sender, RoutedEventArgs e)
    {
        SnowEnabledCheckBox.IsChecked = false;
        _settings.SnowEnabled = false;
        SaveSettings();
        StopOverlay();
    }

    private void StartOverlay()
    {
        if (_overlay is null)
        {
            _overlay = new DesktopOverlayWindow(_settings.SnowIntensity, _settings.BulldozerEnabled);
            _overlay.Closed += (_, _) => _overlay = null;
            _overlay.Show();
        }
        else
        {
            _overlay.UpdateOptions(_settings.SnowIntensity, _settings.BulldozerEnabled);
        }
    }

    private void StopOverlay()
    {
        if (_overlay is null)
            return;

        _overlay.Close();
        _overlay = null;
    }

    private void ResetSettings_Click(object sender, RoutedEventArgs e)
    {
        StopOverlay();
        _loading = true;
        _settings.SnowEnabled = false;
        _settings.BulldozerEnabled = true;
        _settings.SnowIntensity = 45;
        SnowEnabledCheckBox.IsChecked = false;
        BulldozerCheckBox.IsChecked = true;
        IntensitySlider.Value = 45;
        IntensityValue.Text = "45%";
        _loading = false;
        SaveSettings();
        MessageBox.Show("Настройки восстановлены.", "WinVibe",
            MessageBoxButton.OK, MessageBoxImage.Information);
    }

    private void SaveSettings()
    {
        try
        {
            SettingsStore.Save(_settings);
        }
        catch (Exception ex)
        {
            MessageBox.Show($"Не удалось сохранить настройки: {ex.Message}", "WinVibe",
                MessageBoxButton.OK, MessageBoxImage.Warning);
        }
    }

    protected override void OnClosed(EventArgs e)
    {
        StopOverlay();
        base.OnClosed(e);
    }
}