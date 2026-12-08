using CommunityToolkit.Mvvm.ComponentModel;
using CommunityToolkit.Mvvm.Input;
using ScriptManager.Core.Localization;
using ScriptManager.Core.Models;

namespace ScriptManager.App.ViewModels;

public sealed record QueueAutoRunOption(QueueAutoRunMode Mode, string Label)
{
    public override string ToString() => Label;
}

/// <summary>
/// The run queue bar on the project page. Which projects run, and what, is chosen in each
/// project card's queue dropdown; the queue runs them in card order.
/// </summary>
public partial class QueueViewModel : ViewModelBase
{
    /// <summary>The Child Session, for the queue bar's "View Child Session" button (shown while connected).</summary>
    [ObservableProperty]
    private ChildSessionViewModel? _childSession;

    public QueueViewModel(PowerCountdownViewModel countdown)
    {
        Countdown = countdown;
        _queueStatusText = Loc.Get("Queue_Idle");
    }

    /// <summary>The countdown before the post-queue power action.</summary>
    public PowerCountdownViewModel Countdown { get; }

    /// <summary>The next automatic run and the action after the queue, from the scheduling page.</summary>
    [ObservableProperty]
    private string _scheduleSummaryText = string.Empty;

    public Action? OpenSchedulingHandler { get; set; }

    [RelayCommand]
    private void OpenScheduling() => OpenSchedulingHandler?.Invoke();

    [ObservableProperty]
    [NotifyPropertyChangedFor(nameof(CanStartQueue))]
    [NotifyPropertyChangedFor(nameof(CanStopQueue))]
    private bool _isQueueRunning;

    /// <summary>
    /// Stop was clicked and the queue is winding down: the stop button stays disabled until the queue has
    /// actually stopped, so it cannot be clicked again.
    /// </summary>
    [ObservableProperty]
    [NotifyPropertyChangedFor(nameof(CanStopQueue))]
    [NotifyPropertyChangedFor(nameof(StopButtonText))]
    private bool _isStopping;

    public bool CanStopQueue => IsQueueRunning && !IsStopping;

    public string StopButtonText => Loc.Get(IsStopping ? "Queue_StoppingBtn" : "Queue_StopBtn");

    partial void OnIsQueueRunningChanged(bool value)
    {
        if (!value) IsStopping = false;
    }

    [ObservableProperty]
    [NotifyPropertyChangedFor(nameof(CanStartQueue))]
    [NotifyPropertyChangedFor(nameof(QueuedCountText))]
    private int _queuedCount;

    [ObservableProperty]
    [NotifyPropertyChangedFor(nameof(CanStartQueue))]
    [NotifyPropertyChangedFor(nameof(QueuedCountText))]
    private int _pendingCount;

    [ObservableProperty]
    [NotifyPropertyChangedFor(nameof(ShowQueueStatus))]
    private string _queueStatusText;

    /// <summary>The status line is hidden while it only says the queue is idle: the start button says that already.</summary>
    public bool ShowQueueStatus => !string.IsNullOrEmpty(QueueStatusText) && QueueStatusText != Loc.Get("Queue_Idle");

    public bool CanStartQueue => !IsQueueRunning && PendingCount > 0;

    public string QueuedCountText => QueuedCount == 0
        ? Loc.Get("Queue_EmptyHint")
        : PendingCount == 0
            ? Loc.Format("Queue_AllCompleted", QueuedCount)
            : PendingCount < QueuedCount
                ? Loc.Format("Queue_PendingAndSkipped", QueuedCount, PendingCount, QueuedCount - PendingCount)
                : Loc.Format("Queue_QueuedOrder", QueuedCount);

    public void RefreshLocalization()
    {
        OnPropertyChanged(nameof(QueuedCountText));
        OnPropertyChanged(nameof(StopButtonText));
        if (!IsQueueRunning)
        {
            QueueStatusText = Loc.Get("Queue_Idle");
        }
    }

    public Func<Task>? RunQueueHandler { get; set; }
    public Func<Task>? StopQueueHandler { get; set; }

    [RelayCommand]
    private async Task StartQueueAsync()
    {
        if (RunQueueHandler is not null)
        {
            await RunQueueHandler();
        }
    }

    [RelayCommand]
    private async Task StopQueueAsync()
    {
        if (!CanStopQueue) return;
        IsStopping = true;
        if (StopQueueHandler is not null)
        {
            await StopQueueHandler();
        }
    }
}
