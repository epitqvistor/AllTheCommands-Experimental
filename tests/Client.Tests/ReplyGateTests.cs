using DualMod.AllTheCommands.Client.Net;
using Xunit;

namespace AllTheCommands.Client.Tests;

public sealed class ReplyGateTests
{
    [Fact]
    public void RunsAtOnceWhileTheWindowCanTakeIt()
    {
        var seen = new List<int>();
        var gate = new ReplyGate(() => true);
        gate.Run(() => seen.Add(1));
        Assert.Equal([1], seen);
        Assert.Equal(0, gate.Held);
    }

    [Fact]
    public void HoldsRepliesWhileNotLiveAndHandsThemOnInOrder()
    {
        bool live = false;
        var seen = new List<int>();
        var gate = new ReplyGate(() => live);
        gate.Run(() => seen.Add(1));
        gate.Run(() => seen.Add(2));
        gate.Flush();
        Assert.Empty(seen);

        live = true;
        gate.Run(() => seen.Add(3)); // behind the held ones, not ahead of them
        Assert.Empty(seen);
        gate.Flush();
        Assert.Equal([1, 2, 3], seen);
        Assert.Equal(0, gate.Held);
    }

    [Fact]
    public void StopsHandingOnWhenAReplyLeavesTheWindowNotLive()
    {
        bool live = false;
        var seen = new List<int>();
        var gate = new ReplyGate(() => live);
        gate.Run(() => { seen.Add(1); live = false; });
        gate.Run(() => seen.Add(2));
        live = true;
        gate.Flush();
        Assert.Equal([1], seen);
        Assert.Equal(1, gate.Held);
        live = true;
        gate.Flush();
        Assert.Equal([1, 2], seen);
    }
}
