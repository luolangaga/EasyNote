using Microsoft.UI.Xaml;
using Microsoft.UI.Xaml.Controls;
using Microsoft.UI.Xaml.Input;

namespace EasyNote.Controls;

public sealed partial class GridSplitter : UserControl
{
    private bool _isDragging;
    private Grid? _parentGrid;
    private double _dragStartX;
    private double _prevColStartWidth;
    private double _nextColStartWidth;

    public Orientation Orientation
    {
        get => (Orientation)GetValue(OrientationProperty);
        set => SetValue(OrientationProperty, value);
    }

    public static readonly DependencyProperty OrientationProperty =
        DependencyProperty.Register(nameof(Orientation), typeof(Orientation), typeof(GridSplitter), new PropertyMetadata(Orientation.Vertical));

    public GridSplitter()
    {
        InitializeComponent();
    }

    protected override void OnPointerPressed(PointerRoutedEventArgs e)
    {
        base.OnPointerPressed(e);
        _isDragging = true;
        _parentGrid = this.Parent as Grid;
        if (_parentGrid is null) return;

        if (Orientation == Orientation.Vertical)
        {
            var idx = Grid.GetColumn(this);
            _prevColStartWidth = _parentGrid.ColumnDefinitions[idx - 1].ActualWidth;
            _nextColStartWidth = _parentGrid.ColumnDefinitions[idx + 1].ActualWidth;
            _dragStartX = e.GetCurrentPoint(_parentGrid).Position.X;
        }
        else
        {
            var idx = Grid.GetRow(this);
            _prevColStartWidth = _parentGrid.RowDefinitions[idx - 1].ActualHeight;
            _nextColStartWidth = _parentGrid.RowDefinitions[idx + 1].ActualHeight;
            _dragStartX = e.GetCurrentPoint(_parentGrid).Position.Y;
        }

        CapturePointer(e.Pointer);
        SplitterFill.Opacity = 0.8;
        e.Handled = true;
    }

    protected override void OnPointerMoved(PointerRoutedEventArgs e)
    {
        base.OnPointerMoved(e);
        if (!_isDragging || _parentGrid is null) return;

        if (Orientation == Orientation.Vertical)
        {
            var currentX = e.GetCurrentPoint(_parentGrid).Position.X;
            var delta = currentX - _dragStartX;
            AdjustColumnWidths(delta);
        }
        else
        {
            var currentY = e.GetCurrentPoint(_parentGrid).Position.Y;
            var delta = currentY - _dragStartX;
            AdjustRowHeights(delta);
        }
    }

    protected override void OnPointerReleased(PointerRoutedEventArgs e)
    {
        base.OnPointerReleased(e);
        _isDragging = false;
        ReleasePointerCapture(e.Pointer);
        SplitterFill.Opacity = 0.4;
        e.Handled = true;
    }

    protected override void OnPointerEntered(PointerRoutedEventArgs e)
    {
        base.OnPointerEntered(e);
        if (!_isDragging) SplitterFill.Opacity = 0.7;
    }

    protected override void OnPointerExited(PointerRoutedEventArgs e)
    {
        base.OnPointerExited(e);
        if (!_isDragging) SplitterFill.Opacity = 0.4;
    }

    private void AdjustColumnWidths(double delta)
    {
        if (_parentGrid is null) return;
        var idx = Grid.GetColumn(this);
        if (idx < 1 || idx >= _parentGrid.ColumnDefinitions.Count - 1) return;

        var prevCol = _parentGrid.ColumnDefinitions[idx - 1];
        var nextCol = _parentGrid.ColumnDefinitions[idx + 1];

        var newPrev = Math.Max(80, _prevColStartWidth + delta);
        var newNext = Math.Max(80, _nextColStartWidth - delta);

        prevCol.Width = new GridLength(newPrev);
        nextCol.Width = new GridLength(newNext);
    }

    private void AdjustRowHeights(double delta)
    {
        if (_parentGrid is null) return;
        var idx = Grid.GetRow(this);
        if (idx < 1 || idx >= _parentGrid.RowDefinitions.Count - 1) return;

        var prevRow = _parentGrid.RowDefinitions[idx - 1];
        var nextRow = _parentGrid.RowDefinitions[idx + 1];

        var newPrev = Math.Max(60, _prevColStartWidth + delta);
        var newNext = Math.Max(60, _nextColStartWidth - delta);

        prevRow.Height = new GridLength(newPrev);
        nextRow.Height = new GridLength(newNext);
    }
}