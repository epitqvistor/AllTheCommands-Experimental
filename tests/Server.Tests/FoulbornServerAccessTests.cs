using DualMod.AllTheCommands.Server;
using DualMod.AllTheCommands.Server.Foulborn;
using DualMod.AllTheCommands.Shared;
using LocalExile.Client.ServerBridge;
using Xunit;

namespace AllTheCommands.Server.Tests;

/// <summary>The Item Creator answers only players GM Commands is loaded for, and builds free-mode items only when the
/// server's freeMode setting is on.</summary>
public sealed class FoulbornServerAccessTests
{
    private sealed class NullSink : IGatewayPacketSink
    {
        public Task SendPacketAsync(string connectionId, ushort opcode, ReadOnlyMemory<byte> payload, CancellationToken cancellationToken = default) => Task.CompletedTask;
        public Task SendChatReplyAsync(string connectionId, string text, CancellationToken cancellationToken = default) => Task.CompletedTask;
    }

    private sealed class Commands : ICommandHost
    {
        public bool Loaded { get; set; } = true;
        public bool HasItem { get; set; } = true;
        public bool HasItemGive { get; set; } = true;

        public (IReadOnlyList<CommandInfo>? Commands, string? Error) GetCommands(string connectionId) => Loaded
            ? ([new CommandInfo("heal", "/heal", []),
                .. HasItem ? new[] { new CommandInfo("item", "/item", []) } : [],
                .. HasItemGive ? new[] { new CommandInfo("item_give", "/item_give", []) } : []], null)
            : (null, "not loaded");

        public Task<CommandRunResult> RunAsync(string connectionId, string commandLine, CancellationToken cancellationToken) =>
            throw new NotSupportedException();

        public IEnumerable<ValueOption>? GetValues(string kind) => null;
    }

    /// <summary>No game data: a request that gets past the access checks ends at the catalog with "no data".</summary>
    private sealed class NoData : IFoulbornHost
    {
        public int Asked { get; private set; }

        public IFoulbornCatalog? CatalogFor(string connectionId, out string? error)
        {
            Asked++;
            error = "no data";
            return null;
        }

        public Task<FbBuildOutcome> BuildAsync(string connectionId, FoulbornPlan plan, bool deliver, CancellationToken cancellationToken) =>
            throw new NotSupportedException();

        public Task<FbBuildOutcome> SimpleAsync(string connectionId, FoulbornItemCode code, CancellationToken cancellationToken) =>
            throw new NotSupportedException();

        public int HeldAsked { get; private set; }

        public FoulbornItemCode? Held(string connectionId, out uint itemId, out string? error)
        {
            HeldAsked++;
            itemId = 0;
            error = "nothing held";
            return null;
        }
    }

    private static (FoulbornServer Server, Commands Commands, NoData Host) Create(bool allowFree)
    {
        var commands = new Commands();
        var host = new NoData();
        return (new FoulbornServer(new ClientBridgeHost(new NullSink()), host, new ServerAccess(commands), allowFree), commands, host);
    }

    private static FbBuildRequest Build(bool free) =>
        new(1, new FbSpec(FoulbornMode.Base, "", "base", "rare", 86, 0, false, [], Free: free), Deliver: true);

    [Fact]
    public async Task A_player_without_gm_commands_gets_nothing()
    {
        var (server, commands, host) = Create(allowFree: true);
        commands.Loaded = false;

        FbClassesResponse classes = server.Classes("c1", new FbClassesRequest(1));
        Assert.False(classes.Available);
        Assert.Equal("not loaded", classes.Error);
        FbBuildResponse built = await server.BuildAsync("c1", Build(free: false), default);
        Assert.False(built.Success);
        Assert.Equal("not loaded", built.Message);
        Assert.Equal(0, host.Asked);
    }

    [Fact]
    public async Task Building_needs_the_players_item_command()
    {
        var (server, commands, host) = Create(allowFree: true);
        commands.HasItem = false;

        FbBuildResponse built = await server.BuildAsync("c1", Build(free: false), default);
        Assert.Equal("This needs the /item chat command, which you cannot use on this server.", built.Message);
        Assert.Equal(0, host.Asked);
    }

    [Fact]
    public async Task Free_mode_is_refused_unless_the_server_allows_it()
    {
        var (off, _, offHost) = Create(allowFree: false);
        FbBuildResponse refused = await off.BuildAsync("c1", Build(free: true), default);
        Assert.False(refused.Success);
        Assert.Contains("freeMode", refused.Message);
        Assert.Equal(0, offHost.Asked);
        // A ruled build still goes on to the game data.
        Assert.Equal("no data", (await off.BuildAsync("c1", Build(free: false), default)).Message);

        var (on, _, _) = Create(allowFree: true);
        Assert.Equal("no data", (await on.BuildAsync("c1", Build(free: true), default)).Message);
    }

    [Fact]
    public async Task Item_codes_need_item_give_and_free_mode()
    {
        var import = new FbImportRequest(1, ["ATC:{}"]);
        var (off, _, offHost) = Create(allowFree: false);
        FbImportResponse refused = await off.ImportAsync("c1", import, default);
        Assert.Equal(0, refused.Made);
        Assert.Contains("freeMode", refused.Problems[0]);
        Assert.Equal(["ATC:{}"], refused.Remaining);
        Assert.Equal(0, offHost.Asked);

        var (on, commands, host) = Create(allowFree: true);
        commands.HasItemGive = false;
        Assert.Equal("This needs the /item_give chat command, which you cannot use on this server.", (await on.ImportAsync("c1", import, default)).Problems[0]);
        commands.Loaded = false;
        Assert.Equal("not loaded", on.HeldItem("c1", new FbHeldItemRequest(2)).Error);
        Assert.Equal("not loaded", on.ModLookup("c1", new FbModLookupRequest(3, ["x"])).Error);
        Assert.Equal(0, host.Asked);
        Assert.Equal(0, host.HeldAsked);
    }
}
