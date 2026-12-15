using Avalonia;
using Avalonia.Controls;
using Avalonia.Input;
using Avalonia.Media;

namespace Pokedex.Views;

public partial class WorldView : UserControl
{
    private Matrix _matrix = Matrix.Identity;
    private Point? _dragFrom;

    public WorldView()
    {
        InitializeComponent();
        MapHost.PointerWheelChanged += OnWheel;
        MapHost.PointerPressed += OnPressed;
        MapHost.PointerMoved += OnMoved;
        MapHost.PointerReleased += (_, _) => _dragFrom = null;
        // A new map always starts fully zoomed out
        MapPicture.PropertyChanged += (_, e) => { if (e.Property == Image.SourceProperty) Reset(); };
    }

    private void Apply() => MapPicture.RenderTransform = new MatrixTransform(_matrix);

    private void Reset()
    {
        _matrix = Matrix.Identity;
        Apply();
    }

    private void OnWheel(object? sender, PointerWheelEventArgs e)
    {
        double factor = e.Delta.Y > 0 ? 1.15 : 1 / 1.15;
        double next = _matrix.M11 * factor;
        if (next < 1) { Reset(); return; }
        if (next > 10) return;
        // Zoom around the cursor so the point under it stays put
        var p = e.GetPosition(MapPicture.Parent as Visual ?? MapHost);
        _matrix = _matrix * Matrix.CreateTranslation(-p.X, -p.Y) * Matrix.CreateScale(factor, factor) * Matrix.CreateTranslation(p.X, p.Y);
        Apply();
        e.Handled = true;
    }

    private void OnPressed(object? sender, PointerPressedEventArgs e)
    {
        if (e.ClickCount == 2) { Reset(); return; }
        if (e.GetCurrentPoint(MapHost).Properties.IsLeftButtonPressed) _dragFrom = e.GetPosition(MapHost);
    }

    private void OnMoved(object? sender, PointerEventArgs e)
    {
        if (_dragFrom is not Point from) return;
        var now = e.GetPosition(MapHost);
        _matrix = _matrix * Matrix.CreateTranslation(now.X - from.X, now.Y - from.Y);
        _dragFrom = now;
        Apply();
    }
}
