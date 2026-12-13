using System.Runtime.InteropServices;
using System.Windows;
using System.Windows.Interop;
using System.Windows.Media;
using System.Windows.Threading;
using WinVibe.Services;

namespace WinVibe.Effects;

public sealed class DesktopOverlayWindow : Window
{
    private readonly OverlaySurface _surface;
    private readonly DispatcherTimer _timer;
    private readonly Random _random = new();
    private readonly List<SnowParticle> _particles = new();

    private int _intensity;
    private bool _bulldozerEnabled;
    private double _snowDepth;
    private double _bulldozerX = -140;
    private double _clearedUntil;
    private bool _isClearing;

    public DesktopOverlayWindow(int intensity, bool bulldozerEnabled)
    {
        _intensity = Math.Clamp(intensity, 5, 100);
        _bulldozerEnabled = bulldozerEnabled;

        Width = SystemParameters.PrimaryScreenWidth;
        Height = SystemParameters.PrimaryScreenHeight;
        Left = 0;
        Top = 0;
        WindowStyle = WindowStyle.None;
        ResizeMode = ResizeMode.NoResize;
        AllowsTransparency = true;
        Background = Brushes.Transparent;
        ShowInTaskbar = false;
        Topmost = true;
        ShowActivated = false;
        IsHitTestVisible = false;

        _surface = new OverlaySurface();
        Content = _surface;
        _surface.BulldozerEnabled = _bulldozerEnabled;

        RebuildParticles();

        SourceInitialized += ApplyClickThroughStyle;
        _timer = new DispatcherTimer(DispatcherPriority.Render)
        {
            Interval = TimeSpan.FromMilliseconds(33)
        };
        _timer.Tick += OnFrame;
        Closed += (_, _) => _timer.Stop();
    }

    public void UpdateOptions(int intensity, bool bulldozerEnabled)
    {
        var nextIntensity = Math.Clamp(intensity, 5, 100);
        if (nextIntensity != _intensity)
        {
            _intensity = nextIntensity;
            RebuildParticles();
        }

        _bulldozerEnabled = bulldozerEnabled;
        if (!_bulldozerEnabled)
        {
            _isClearing = false;
            _clearedUntil = 0;
        }

        _surface.BulldozerEnabled = _bulldozerEnabled;
        _surface.InvalidateVisual();
    }

    protected override void OnContentRendered(EventArgs e)
    {
        base.OnContentRendered(e);
        _timer.Start();
    }

    private void RebuildParticles()
    {
        _particles.Clear();
        var width = Math.Max(1, SystemParameters.PrimaryScreenWidth);
        var height = Math.Max(1, SystemParameters.PrimaryScreenHeight);

        for (var i = 0; i < _intensity; i++)
        {
            _particles.Add(new SnowParticle
            {
                X = _random.NextDouble() * width,
                Y = _random.NextDouble() * height,
                Size = 1.5 + _random.NextDouble() * 3.2,
                Speed = 0.7 + _random.NextDouble() * 1.8,
                Drift = (_random.NextDouble() - 0.5) * 0.75
            });
        }
    }

    private void OnFrame(object? sender, EventArgs e)
    {
        var width = ActualWidth > 0 ? ActualWidth : SystemParameters.PrimaryScreenWidth;
        var height = ActualHeight > 0 ? ActualHeight : SystemParameters.PrimaryScreenHeight;

        foreach (var particle in _particles)
        {
            particle.X += particle.Drift;
            particle.Y += particle.Speed;

            if (particle.Y > height + 8)
            {
                particle.Y = -8;
                particle.X = _random.NextDouble() * width;
            }

            if (particle.X < -8) particle.X = width + 8;
            if (particle.X > width + 8) particle.X = -8;
        }

        var taskbarTop = TaskbarService.GetTaskbarTop();

        if (_isClearing)
        {
            _bulldozerX += 5.5;
            _clearedUntil = Math.Clamp(_bulldozerX + 104, 0, width);

            if (_bulldozerX > width + 150)
            {
                _isClearing = false;
                _snowDepth = 0;
                _clearedUntil = 0;
                _bulldozerX = -140;
            }
        }
        else
        {
            _snowDepth = Math.Min(_bulldozerEnabled ? 19 : 28, _snowDepth + 0.022);

            if (_bulldozerEnabled && _snowDepth >= 19)
            {
                _isClearing = true;
                _bulldozerX = -140;
                _clearedUntil = 0;
            }
        }

        _surface.UpdateFrame(_particles, taskbarTop, _snowDepth, _clearedUntil,
            _isClearing, _bulldozerX, _bulldozerEnabled);
    }

    private void ApplyClickThroughStyle(object? sender, EventArgs e)
    {
        var handle = new WindowInteropHelper(this).Handle;
        var style = GetWindowLongPtr(handle, GwlExStyle).ToInt64();
        style |= WsExTransparent | WsExToolWindow | WsExNoActivate;
        SetWindowLongPtr(handle, GwlExStyle, new IntPtr(style));
    }

    private const int GwlExStyle = -20;
    private const long WsExTransparent = 0x00000020L;
    private const long WsExToolWindow = 0x00000080L;
    private const long WsExNoActivate = 0x08000000L;

    [DllImport("user32.dll", EntryPoint = "GetWindowLongPtrW")]
    private static extern IntPtr GetWindowLongPtr(IntPtr handle, int index);

    [DllImport("user32.dll", EntryPoint = "SetWindowLongPtrW")]
    private static extern IntPtr SetWindowLongPtr(IntPtr handle, int index, IntPtr value);

    private sealed class SnowParticle
    {
        public double X { get; set; }
        public double Y { get; set; }
        public double Size { get; set; }
        public double Speed { get; set; }
        public double Drift { get; set; }
    }

    private sealed class OverlaySurface : FrameworkElement
    {
        private IReadOnlyList<SnowParticle> _particles = Array.Empty<SnowParticle>();
        private double _taskbarTop;
        private double _snowDepth;
        private double _clearedUntil;
        private double _bulldozerX;
        private bool _isClearing;

        public bool BulldozerEnabled { get; set; }

        public void UpdateFrame(IReadOnlyList<SnowParticle> particles, double taskbarTop,
            double snowDepth, double clearedUntil, bool isClearing, double bulldozerX,
            bool bulldozerEnabled)
        {
            _particles = particles;
            _taskbarTop = taskbarTop;
            _snowDepth = snowDepth;
            _clearedUntil = clearedUntil;
            _isClearing = isClearing;
            _bulldozerX = bulldozerX;
            BulldozerEnabled = bulldozerEnabled;
            InvalidateVisual();
        }

        protected override void OnRender(DrawingContext drawingContext)
        {
            base.OnRender(drawingContext);

            foreach (var particle in _particles)
            {
                var alpha = (byte)Math.Clamp(170 + particle.Size * 20, 0, 245);
                var brush = new SolidColorBrush(Color.FromArgb(alpha, 244, 249, 255));
                drawingContext.DrawEllipse(brush, null,
                    new Point(particle.X, particle.Y), particle.Size, particle.Size);
            }

            if (_snowDepth > 0.5)
            {
                var start = Math.Clamp(_clearedUntil, 0, ActualWidth);
                var remainingWidth = Math.Max(0, ActualWidth - start);
                if (remainingWidth > 0)
                {
                    var snowBrush = new SolidColorBrush(Color.FromArgb(238, 235, 244, 252));
                    drawingContext.DrawRoundedRectangle(snowBrush, null,
                        new Rect(start, _taskbarTop - _snowDepth, remainingWidth, _snowDepth + 6), 5, 5);

                    for (var x = start + 8; x < ActualWidth; x += 27)
                    {
                        drawingContext.DrawEllipse(snowBrush, null,
                            new Point(x, _taskbarTop - _snowDepth + 1), 8, 3.5);
                    }
                }
            }

            if (_isClearing && BulldozerEnabled)
                DrawBulldozer(drawingContext);
        }

        private void DrawBulldozer(DrawingContext dc)
        {
            var x = _bulldozerX;
            var y = _taskbarTop - Math.Max(17, _snowDepth) - 42;

            var yellow = new SolidColorBrush(Color.FromRgb(238, 174, 55));
            var darkYellow = new SolidColorBrush(Color.FromRgb(190, 124, 26));
            var glass = new SolidColorBrush(Color.FromRgb(117, 177, 220));
            var metal = new SolidColorBrush(Color.FromRgb(151, 164, 178));
            var tire = new SolidColorBrush(Color.FromRgb(35, 43, 55));
            var hub = new SolidColorBrush(Color.FromRgb(175, 187, 198));

            dc.DrawRoundedRectangle(yellow, null, new Rect(x + 18, y + 17, 74, 22), 5, 5);
            dc.DrawRoundedRectangle(darkYellow, null, new Rect(x + 15, y + 34, 85, 8), 4, 4);

            var cabin = new StreamGeometry();
            using (var context = cabin.Open())
            {
                context.BeginFigure(new Point(x + 43, y + 18), true, true);
                context.LineTo(new Point(x + 49, y - 2), true, false);
                context.LineTo(new Point(x + 81, y - 2), true, false);
                context.LineTo(new Point(x + 91, y + 18), true, false);
            }
            cabin.Freeze();
            dc.DrawGeometry(yellow, null, cabin);
            dc.DrawRoundedRectangle(glass, null, new Rect(x + 53, y + 2, 24, 13), 3, 3);
            dc.DrawRectangle(darkYellow, null, new Rect(x + 48, y + 15, 42, 4));

            foreach (var wheelX in new[] { x + 35, x + 82 })
            {
                dc.DrawEllipse(tire, null, new Point(wheelX, y + 41), 10, 10);
                dc.DrawEllipse(hub, null, new Point(wheelX, y + 41), 4, 4);
            }

            var blade = new StreamGeometry();
            using (var context = blade.Open())
            {
                context.BeginFigure(new Point(x + 91, y + 22), true, true);
                context.LineTo(new Point(x + 119, y + 29), true, false);
                context.LineTo(new Point(x + 113, y + 47), true, false);
                context.LineTo(new Point(x + 91, y + 39), true, false);
            }
            blade.Freeze();
            dc.DrawGeometry(metal, new Pen(new SolidColorBrush(Color.FromRgb(104, 117, 132)), 1.2), blade);
        }
    }
}