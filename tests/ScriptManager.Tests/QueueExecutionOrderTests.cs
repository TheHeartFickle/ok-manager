using ScriptManager.Core.Services;

namespace ScriptManager.Tests;

public sealed class QueueExecutionOrderTests
{
    private sealed record Item(string Id, bool NeedsChildSession);

    [Fact]
    public void Order_PrioritizesOtherChildSessionItemsOnceChildSessionStarts()
    {
        var items = new[]
        {
            new Item("m7a", true),
            new Item("maa", false),
            new Item("okww", true),
            new Item("bettergi", true)
        };

        var ordered = QueueExecutionOrder.Order(items, i => i.NeedsChildSession);

        Assert.Equal(new[] { "m7a", "okww", "bettergi", "maa" }, ordered.Select(i => i.Id));
    }

    [Fact]
    public void Order_PreservesPrefixBeforeFirstChildSessionItem()
    {
        var items = new[]
        {
            new Item("maa-1", false),
            new Item("m7a", true),
            new Item("maa-2", false),
            new Item("okww", true),
            new Item("maa-3", false)
        };

        var ordered = QueueExecutionOrder.Order(items, i => i.NeedsChildSession);

        Assert.Equal(new[] { "maa-1", "m7a", "okww", "maa-2", "maa-3" }, ordered.Select(i => i.Id));
    }

    [Fact]
    public void Order_PrioritizesAllChildSessionItemsImmediatelyWhenChildSessionAlreadyActive()
    {
        var items = new[]
        {
            new Item("maa-1", false),
            new Item("m7a", true),
            new Item("maa-2", false),
            new Item("okww", true)
        };

        var ordered = QueueExecutionOrder.Order(items, i => i.NeedsChildSession, childSessionAlreadyActive: true);

        Assert.Equal(new[] { "m7a", "okww", "maa-1", "maa-2" }, ordered.Select(i => i.Id));
    }

    [Fact]
    public void Order_LeavesOrderUnchangedWhenNoChildSessionItems()
    {
        var items = new[]
        {
            new Item("maa-1", false),
            new Item("maa-2", false)
        };

        var ordered = QueueExecutionOrder.Order(items, i => i.NeedsChildSession);

        Assert.Equal(new[] { "maa-1", "maa-2" }, ordered.Select(i => i.Id));
    }

    [Fact]
    public void Order_LeavesOrderUnchangedWhenAlreadyContiguous()
    {
        var items = new[]
        {
            new Item("m7a", true),
            new Item("okww", true),
            new Item("bettergi", true),
            new Item("maa", false)
        };

        var ordered = QueueExecutionOrder.Order(items, i => i.NeedsChildSession);

        Assert.Equal(new[] { "m7a", "okww", "bettergi", "maa" }, ordered.Select(i => i.Id));
    }

    private sealed class MutableItem(string id, bool needsChildSession, bool inQueue)
    {
        public string Id { get; } = id;
        public bool NeedsChildSession { get; } = needsChildSession;
        public bool InQueue { get; set; } = inQueue;
    }

    [Fact]
    public void SelectRemaining_ReflectsLiveDisableAndAddDuringQueueRun()
    {
        var items = new List<MutableItem>
        {
            new("m7a", true, true),
            new("maa", false, true),
            new("okww", true, true),
            new("bettergi", true, false),
            new("alas", false, false)
        };
        var visited = new HashSet<string>(StringComparer.OrdinalIgnoreCase);
        var executed = new List<string>();
        var childSessionActive = false;

        while (true)
        {
            var remaining = QueueExecutionOrder.SelectRemaining(
                items,
                i => i.InQueue && !visited.Contains(i.Id),
                i => i.NeedsChildSession,
                childSessionActive);
            if (remaining.Count == 0)
                break;

            var next = remaining[0];
            visited.Add(next.Id);
            executed.Add(next.Id);
            if (next.NeedsChildSession)
                childSessionActive = true;

            if (next.Id == "m7a")
            {
                // Disable unexecuted "okww" and add "bettergi" (child session) + "alas" (main desktop) mid-run.
                items.Single(i => i.Id == "okww").InQueue = false;
                items.Single(i => i.Id == "bettergi").InQueue = true;
                items.Single(i => i.Id == "alas").InQueue = true;
            }
        }

        // "okww" was disabled before execution; "bettergi" ran while child session was active; "alas" ran after "maa".
        Assert.Equal(new[] { "m7a", "bettergi", "maa", "alas" }, executed);
    }
}
