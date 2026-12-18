// VierAI-fied (AI generated code): diagnostic logging for /qs and OpenMainWindow routing without logging chat text or symbols.
using System;

namespace QuickSymbols;

public sealed unsafe partial class Plugin
{
    private void VierAILogCommandPath(string path, string? owner, string? recentOwner, bool nativeChatVisible)
    {
        var ownerText = string.IsNullOrWhiteSpace(owner) ? "none" : owner;
        var recentText = string.IsNullOrWhiteSpace(recentOwner) ? "none" : recentOwner;
        Log.Information($"QuickSymbols /qs path={path} owner={ownerText} recentOwner={recentText} nativeChatVisible={nativeChatVisible} ButtonPlacement={this.Config.ButtonPlacement}");
    }

    private void VierAILogCommandPath(string path, string? owner = null)
    {
        var recentOwner = this.VierAIRecentWatchedOwner();
        var nativeChatVisible = this.TryGetNativeChatButtonPlacement(out _, out _, out _);
        this.VierAILogCommandPath(path, owner, recentOwner, nativeChatVisible);
    }
}
