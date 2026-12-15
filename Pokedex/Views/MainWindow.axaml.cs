using Avalonia;
using Avalonia.Controls;
using Avalonia.VisualTree;
using Avalonia.Input;
using Pokedex.ViewModels;

namespace Pokedex.Views;

public partial class MainWindow : Window
{
    public MainWindow()
    {
        InitializeComponent();
        PointerMoved += OnPointerMoved;
        PointerPressed += OnPointerPressed;
    }

    // No system frame, so dragging the header and the window edges is handled here
    private const double Edge = 6;

    private WindowEdge? EdgeAt(Point p)
    {
        if (_maximized) return null;
        bool l = p.X < Edge, r = p.X > Bounds.Width - Edge, t = p.Y < Edge, b = p.Y > Bounds.Height - Edge;
        if (t && l) return WindowEdge.NorthWest;
        if (t && r) return WindowEdge.NorthEast;
        if (b && l) return WindowEdge.SouthWest;
        if (b && r) return WindowEdge.SouthEast;
        if (l) return WindowEdge.West;
        if (r) return WindowEdge.East;
        if (t) return WindowEdge.North;
        if (b) return WindowEdge.South;
        return null;
    }

    private void OnPointerMoved(object? sender, PointerEventArgs e)
    {
        var pos = e.GetPosition(this);
        // Pointing hand over anything clickable, set here as well as in the styles so it can't be missed
        bool clickable = false;
        for (var v = this.InputHitTest(pos) as Visual; v != null && !ReferenceEquals(v, this); v = v.GetVisualParent()) {
            if (v is Button or ComboBox or ListBoxItem or ComboBoxItem) { clickable = true; break; }
        }
        Cursor = clickable ? new Cursor(StandardCursorType.Hand) : EdgeAt(pos) switch {
            WindowEdge.North or WindowEdge.South => new Cursor(StandardCursorType.SizeNorthSouth),
            WindowEdge.West or WindowEdge.East => new Cursor(StandardCursorType.SizeWestEast),
            WindowEdge.NorthWest or WindowEdge.SouthEast => new Cursor(StandardCursorType.TopLeftCorner),
            WindowEdge.NorthEast or WindowEdge.SouthWest => new Cursor(StandardCursorType.TopRightCorner),
            _ => null,
        };
    }

    private void OnPointerPressed(object? sender, PointerPressedEventArgs e)
    {
        var point = e.GetCurrentPoint(this);
        if (!point.Properties.IsLeftButtonPressed) return;
        if (EdgeAt(point.Position) is WindowEdge edge) {
            BeginResizeDrag(edge, e);
        } else if (!e.Handled && point.Position.Y < 100) {
            if (e.ClickCount == 2) OnMaximize(null, null);
            else if (!_maximized) BeginMoveDrag(e);
        }
    }

    private void OnMinimize(object? sender, Avalonia.Interactivity.RoutedEventArgs e) => WindowState = WindowState.Minimized;

    // The system maximize overflows the screen on a frameless window, so "maximize" fills the work area by hand
    private bool _maximized;
    private PixelPoint _restorePos;
    private double _restoreWidth, _restoreHeight;

    private void OnMaximize(object? sender, Avalonia.Interactivity.RoutedEventArgs? e)
    {
        if (_maximized) {
            _maximized = false;
            Width = _restoreWidth;
            Height = _restoreHeight;
            Position = _restorePos;
            return;
        }
        var screen = Screens.ScreenFromWindow(this) ?? Screens.Primary;
        if (screen == null) return;
        _restorePos = Position;
        _restoreWidth = Width;
        _restoreHeight = Height;
        _maximized = true;
        var area = screen.WorkingArea;
        Position = area.TopLeft;
        Width = area.Width / screen.Scaling;
        Height = area.Height / screen.Scaling;
    }
    private void OnClose(object? sender, Avalonia.Interactivity.RoutedEventArgs e) => Close();

    // The suggestions come from the view model's local index, so there's no request per keystroke
    private void OnPopulating(object? sender, PopulatingEventArgs e)
    {
        if (sender is AutoCompleteBox box && DataContext is MainViewModel vm) {
            box.ItemsSource = vm.Suggest(e.Parameter ?? "");
            box.PopulateComplete();
        }
    }

    private void OnSuggestionChosen(object? sender, SelectionChangedEventArgs e)
    {
        if (e.AddedItems.Count > 0 && e.AddedItems[0] is SearchSuggestion pick && DataContext is MainViewModel vm) {
            vm.SearchText = pick.Name;
            vm.SearchCommand.Execute(null);
        }
    }

    private void OnSearchKeyDown(object? sender, KeyEventArgs e)
    {
        if (e.Key == Key.Enter && sender is AutoCompleteBox box && DataContext is MainViewModel vm) {
            vm.SearchText = box.Text ?? "";
            vm.SearchCommand.Execute(null);
        }
    }
}
