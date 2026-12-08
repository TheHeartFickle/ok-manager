using Avalonia;
using Avalonia.Animation;
using Avalonia.Animation.Easings;
using Avalonia.Controls;
using Avalonia.Controls.Primitives;
using Avalonia.Input;
using Avalonia.Interactivity;
using Avalonia.Media;
using Avalonia.Media.Transformation;
using Avalonia.Platform.Storage;
using Avalonia.Threading;
using Avalonia.VisualTree;
using ScriptManager.App.ViewModels;
using ScriptManager.Core.Localization;

namespace ScriptManager.App.Views;

public partial class ScriptsView : UserControl
{
    /// <summary>Pointer travel before a press on a card becomes a drag, so clicks still work.</summary>
    private const double DragThreshold = 6;

    /// <summary>Distance from the list's visible top/bottom edge that scrolls while dragging.</summary>
    private const double AutoScrollEdge = 40;

    /// <summary>How long other cards take to slide aside, and the dropped card to settle.</summary>
    private static readonly TimeSpan SlideDuration = TimeSpan.FromMilliseconds(180);

    /// <summary>Opacity of the cards in the other group (queued / not queued) while a card is dragged.</summary>
    private const double OtherGroupOpacity = 0.45;

    private ScriptItemViewModel? _pressedItem;
    private Point _pressPoint;
    private bool _dragging;
    private bool _settling;
    private DragSession? _session;

    /// <summary>
    /// Card layout captured when a drag starts. The list itself is not changed while dragging: the dragged
    /// card follows the pointer and the others slide aside with transforms; the order changes on drop.
    /// </summary>
    private sealed class DragSession
    {
        public required int From { get; init; }
        /// <summary>First and last index the card can move to: its own group, queued or not queued.</summary>
        public required int First { get; init; }
        public required int Last { get; init; }
        public required Control[] Containers { get; init; }
        public required double[] Tops { get; init; }
        public required double[] Heights { get; init; }
        public int Target { get; set; }
        public double Offset { get; set; }
    }

    public ScriptsView()
    {
        InitializeComponent();
        DataContextChanged += (_, _) =>
        {
            if (DataContext is ScriptsViewModel vm)
            {
                vm.PickFolderHandler = PickFolderAsync;
                vm.PickFileHandler = PickFileAsync;
                vm.ConfirmHandler = ConfirmAsync;
                vm.AlertHandler = AlertAsync;
            }
        };

        // Buttons and combo boxes handle their own presses, so only presses on the card itself start a drag.
        ProjectList.AddHandler(PointerPressedEvent, OnCardPressed, RoutingStrategies.Bubble);
        ProjectList.AddHandler(PointerMovedEvent, OnCardMoved, RoutingStrategies.Bubble);
        ProjectList.AddHandler(PointerReleasedEvent, OnCardReleased, RoutingStrategies.Bubble);
        ProjectList.AddHandler(PointerCaptureLostEvent, (_, _) => Drop(), RoutingStrategies.Bubble);
    }

    private ScriptsViewModel? Vm => DataContext as ScriptsViewModel;

    /// <summary>
    /// Uninstall / remove from a card's More menu. The menu lives in a popup, outside this view's tree,
    /// so it calls the page command here instead of binding to it.
    /// </summary>
    private void OnUninstallMenuClick(object? sender, RoutedEventArgs e)
    {
        if (sender is MenuItem { DataContext: ScriptItemViewModel item } && Vm is { } vm
            && vm.UninstallProjectCommand.CanExecute(item))
            vm.UninstallProjectCommand.Execute(item);
    }

    /// <summary>Edit a custom script, from its card's More menu (see <see cref="OnUninstallMenuClick"/>).</summary>
    private void OnEditMenuClick(object? sender, RoutedEventArgs e)
    {
        if (sender is MenuItem { DataContext: ScriptItemViewModel item } && Vm is { } vm
            && vm.EditCustomScriptCommand.CanExecute(item))
            vm.EditCustomScriptCommand.Execute(item);
    }

    // ---- drag to reorder ----

    private void OnCardPressed(object? sender, PointerPressedEventArgs e)
    {
        if (_settling || !e.GetCurrentPoint(ProjectList).Properties.IsLeftButtonPressed) return;
        if (e.Source is not Visual source || IsInsideInteractiveControl(source)) return;

        _pressedItem = source.GetSelfAndVisualAncestors()
            .OfType<Control>()
            .Select(c => c.DataContext)
            .OfType<ScriptItemViewModel>()
            .FirstOrDefault();
        _pressPoint = e.GetPosition(ProjectList);
    }

    private static bool IsInsideInteractiveControl(Visual source)
        => source.GetSelfAndVisualAncestors().Any(v => v is Button or ComboBox or ToggleButton or TextBox or ScrollBar);

    private void OnCardMoved(object? sender, PointerEventArgs e)
    {
        var item = _pressedItem;
        var vm = Vm;
        if (item is null || vm is null) return;

        var position = e.GetPosition(ProjectList);
        if (!_dragging)
        {
            var delta = position - _pressPoint;
            if (Math.Abs(delta.X) < DragThreshold && Math.Abs(delta.Y) < DragThreshold) return;
            if (BeginDrag(vm, item) is not { } session)
            {
                _pressedItem = null;
                return;
            }

            _session = session;
            _dragging = true;
            item.IsDragging = true;
            Cursor = new Cursor(StandardCursorType.SizeAll);
            e.Pointer.Capture(ProjectList);
        }

        UpdateDrag(position.Y);
        AutoScroll(e);
        e.Handled = true;
    }

    private DragSession? BeginDrag(ScriptsViewModel vm, ScriptItemViewModel item)
    {
        var from = vm.Scripts.IndexOf(item);
        var count = vm.Scripts.Count;
        if (from < 0) return null;
        // Queued cards always stay in front, so a card only moves within its own group.
        var (first, last) = vm.GetDragRange(item);
        if (last <= first) return null;

        var containers = new Control[count];
        var tops = new double[count];
        var heights = new double[count];
        for (var i = 0; i < count; i++)
        {
            if (ProjectList.ContainerFromIndex(i) is not { } container ||
                container.TranslatePoint(new Point(0, 0), ProjectList) is not { } topLeft)
                return null;

            containers[i] = container;
            tops[i] = topLeft.Y;
            heights[i] = container.Bounds.Height;

            // Start from an explicit zero offset so the first slide has something to animate from.
            // Other cards slide with an eased transition; the dragged card follows the pointer directly.
            SetOffset(container, 0);
            if (i != from) container.Transitions = SlideTransitions();
            // Dim the other group: those cards cannot be passed.
            if (i < first || i > last) container.Opacity = OtherGroupOpacity;
        }

        containers[from].ZIndex = 1;
        return new DragSession
        {
            From = from, Target = from, First = first, Last = last,
            Containers = containers, Tops = tops, Heights = heights
        };
    }

    /// <summary>Moves the dragged card with the pointer and slides the cards it has passed out of the way.</summary>
    private void UpdateDrag(double pointerY)
    {
        if (_session is not { } s) return;

        var from = s.From;
        var first = s.First;
        var last = s.Last;
        // Keep the card within its group.
        var offset = Math.Clamp(pointerY - _pressPoint.Y,
            s.Tops[first] - s.Tops[from],
            s.Tops[last] + s.Heights[last] - s.Tops[from] - s.Heights[from]);
        s.Offset = offset;
        SetOffset(s.Containers[from], offset);

        // Moving up, a card is passed once the dragged card's top edge crosses its middle; moving down, once
        // the bottom edge does. (Comparing middles fails when cards differ in height: a taller card at the
        // top of the list can never get its middle above a shorter card's.)
        var top = s.Tops[from] + offset;
        var bottom = top + s.Heights[from];
        var target = from;
        for (var i = first; i <= last; i++)
        {
            if (i == from) continue;
            var otherMiddle = s.Tops[i] + s.Heights[i] / 2;
            if (i < from && top < otherMiddle && target == from) target = i;
            if (i > from && bottom > otherMiddle) target = i;
        }
        s.Target = target;

        for (var i = 0; i < s.Containers.Length; i++)
        {
            if (i == from) continue;
            var shift = target < from && i >= target && i < from ? s.Heights[from]
                : target > from && i > from && i <= target ? -s.Heights[from]
                : 0;
            SetOffset(s.Containers[i], shift);
        }
    }

    /// <summary>
    /// Offsets a card vertically. Uses the container's own RenderTransform so a transition on the container
    /// (which is in the visual tree and gets the animation clock) can animate it.
    /// </summary>
    private static void SetOffset(Control container, double y)
    {
        var builder = TransformOperations.CreateBuilder(1);
        builder.AppendTranslate(0, y);
        container.RenderTransform = builder.Build();
    }

    private static Transitions SlideTransitions() => new()
    {
        new TransformOperationsTransition { Property = Visual.RenderTransformProperty, Duration = SlideDuration, Easing = new CubicEaseOut() }
    };

    private void AutoScroll(PointerEventArgs e)
    {
        if (ProjectList.FindAncestorOfType<ScrollViewer>() is not { } scroller) return;
        var y = e.GetPosition(scroller).Y;
        var step = y < AutoScrollEdge ? -20 : y > scroller.Bounds.Height - AutoScrollEdge ? 20 : 0;
        if (step == 0) return;

        var max = Math.Max(0, scroller.Extent.Height - scroller.Viewport.Height);
        scroller.Offset = scroller.Offset.WithY(Math.Clamp(scroller.Offset.Y + step, 0, max));
    }

    private void OnCardReleased(object? sender, PointerReleasedEventArgs e)
    {
        var wasDragging = _dragging;
        Drop();
        if (wasDragging)
        {
            e.Pointer.Capture(null);
            e.Handled = true;
        }
    }

    /// <summary>
    /// Ends a drag: the card glides into its slot, then the list is reordered and the transforms are cleared
    /// in the same frame, so nothing jumps.
    /// </summary>
    private void Drop()
    {
        var item = _pressedItem;
        var session = _session;
        var wasDragging = _dragging;
        _pressedItem = null;
        _session = null;
        _dragging = false;
        if (!wasDragging || item is null || session is null) return;

        Cursor = null;
        _settling = true;

        var from = session.From;
        var target = session.Target;
        var slotOffset = target > from
            ? Enumerable.Range(from + 1, target - from).Sum(i => session.Heights[i])
            : -Enumerable.Range(target, from - target).Sum(i => session.Heights[i]);

        var dragged = session.Containers[from];
        dragged.Transitions = SlideTransitions();
        SetOffset(dragged, slotOffset);

        DispatcherTimer.RunOnce(() =>
        {
            foreach (var container in session.Containers)
            {
                container.Transitions = null;
                container.RenderTransform = null;
                container.ZIndex = 0;
                container.ClearValue(OpacityProperty);
            }
            item.IsDragging = false;
            _settling = false;

            if (Vm is { } vm && target != from)
            {
                vm.MoveProject(from, target);
                _ = vm.SaveProjectOrderAsync();
            }
        }, SlideDuration + TimeSpan.FromMilliseconds(20));
    }

    // ---- dialogs ----

    private async Task<bool> ConfirmAsync(string title, string message, string confirmText)
    {
        if (TopLevel.GetTopLevel(this) is not Window owner) return false;
        return await new ConfirmWindow(title, message, confirmText).ShowDialog<bool>(owner);
    }

    private async Task AlertAsync(string title, string message)
    {
        if (TopLevel.GetTopLevel(this) is not Window owner) return;
        await new ConfirmWindow(title, message, Loc.Get("Common_Ok"), showCancel: false).ShowDialog<bool>(owner);
    }

    private async Task<string?> PickFolderAsync(string title)
    {
        var topLevel = TopLevel.GetTopLevel(this);
        if (topLevel is null) return null;

        var folders = await topLevel.StorageProvider.OpenFolderPickerAsync(new FolderPickerOpenOptions
        {
            Title = title,
            AllowMultiple = false
        });

        return folders.Count > 0 ? folders[0].TryGetLocalPath() : null;
    }

    private async Task<string?> PickFileAsync(string title, IReadOnlyList<string> patterns)
    {
        var topLevel = TopLevel.GetTopLevel(this);
        if (topLevel is null) return null;

        var files = await topLevel.StorageProvider.OpenFilePickerAsync(new FilePickerOpenOptions
        {
            Title = title,
            AllowMultiple = false,
            FileTypeFilter = new[]
            {
                new FilePickerFileType(string.Join(" ", patterns)) { Patterns = patterns.ToList() }
            }
        });

        return files.Count > 0 ? files[0].TryGetLocalPath() : null;
    }
}
