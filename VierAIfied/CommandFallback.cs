// VierAI-fied (AI generated code): /qs and the plugin's "Open" button now work when the game's own chat window is
// hidden (for example when Chat 2 replaces it) or when the button placement is "Keybind only".
//
// Upstream behaviour: /qs opens the popup anchored to the heart button beside the native ChatLog. When ChatLog is not
// visible, Draw() closes that popup on the very next frame, so /qs looks like it does nothing.
//
// Fallback order:
//   1. A plugin chat input (Chat 2, XIM, ...) that used QuickSymbols.WatchInput in the last few seconds gets the picker
//      first through the existing IPC path (QuickSymbols.SymbolSelected), even if the native chat is visible behind it
//      with ButtonPlacement != Keybind Only.
//   2. Otherwise, if the native chat button is visible and ButtonPlacement != Keybind Only, return false so upstream
//      opens its native chat popup.
//   3. Otherwise, if the game chat is visible ("Keybind only"): picker inserts into the game chat (or copies to
//      clipboard if the native text input is not active).
//   4. Nothing to type into: the picker copies the clicked symbol to the clipboard (paste with Ctrl+V).
using System.Diagnostics;

namespace QuickSymbols;

public sealed unsafe partial class Plugin
{
    // Internal owner keys. They never reach other plugins: VierAITryHandleInternalOwner consumes them first.
    private const string VierAIOwnerClipboard = "QuickSymbols.VierAI.Clipboard";
    private const string VierAIOwnerGameChat = "QuickSymbols.VierAI.GameChat";

    // How long after the last WatchInput heartbeat a plugin input still counts as "the chat the user just used".
    // Typing "/qs" + Enter in Chat 2 ends its input's focus a frame or two before the command runs.
    private const long VierAIRecentOwnerMs = 15_000;

    private string? vierAILastWatchedOwner;
    private long vierAILastWatchedAt;
    private bool vierAIClipboardHintShown;

    /// <summary>Hook from WatchInputFromIpc: remember the last plugin input that was active, and when.</summary>
    private void VierAINoteWatchedOwner(string owner)
    {
        this.vierAILastWatchedOwner = owner;
        this.vierAILastWatchedAt = Stopwatch.GetTimestamp();
    }

    private string? VierAIRecentWatchedOwner()
    {
        var owner = this.vierAILastWatchedOwner;
        if (string.IsNullOrWhiteSpace(owner))
        {
            return null;
        }

        var ms = (Stopwatch.GetTimestamp() - this.vierAILastWatchedAt) * 1000 / Stopwatch.Frequency;
        return ms <= VierAIRecentOwnerMs ? owner : null;
    }

    /// <summary>Hook from OnCommand / OpenMainWindow. Returns true when it opened a picker, false to keep the upstream
    /// path (native chat button visible and not keybind-only with no recent watched plugin input).</summary>
    private bool VierAITryOpenCommandFallback()
    {
        return this.VierAITryOpenCommandFallback(out _);
    }

    /// <summary>Hook from OnCommand / OpenMainWindow. Logs and returns the resolved path and whether a picker opened.</summary>
    private bool VierAITryOpenCommandFallback(out string path)
    {
        var recentOwner = this.VierAIRecentWatchedOwner();
        var nativeChatVisible = this.TryGetNativeChatButtonPlacement(out _, out _, out _);

        if (recentOwner != null && this.OpenPickerFromIpc(recentOwner)) // VierAI-fied: prefer recently watched plugin input first
        {
            path = "IpcOwner";
            this.VierAILogCommandPath(path, recentOwner, recentOwner, nativeChatVisible);
            return true;
        }

        if (nativeChatVisible && this.Config.ButtonPlacement != ButtonPlacementKeybindOnly)
        {
            path = "NativePopup";
            this.VierAILogCommandPath(path, null, recentOwner, nativeChatVisible);
            return false;
        }

        if (nativeChatVisible)
        {
            path = "GameChat";
            var opened = this.OpenPickerFromIpc(VierAIOwnerGameChat);
            this.VierAILogCommandPath(path, opened ? VierAIOwnerGameChat : null, recentOwner, nativeChatVisible);
            return opened;
        }

        path = "Clipboard";
        var openedClipboard = this.OpenPickerFromIpc(VierAIOwnerClipboard);
        this.VierAILogCommandPath(path, openedClipboard ? VierAIOwnerClipboard : null, recentOwner, nativeChatVisible);
        return openedClipboard;
    }

    /// <summary>Hook from SendSymbolToIpcOwner: handles the internal owner keys. Returns true when handled.</summary>
    private bool VierAITryHandleInternalOwner(string owner, string symbol)
    {
        if (owner == VierAIOwnerClipboard)
        {
            this.VierAICopyToClipboardWithHint(symbol);
            return true;
        }

        if (owner == VierAIOwnerGameChat)
        {
            if (!this.VierAINativeChatInputActive()) // VierAI-fied: avoid dropping clicks when native chat is inactive
            {
                this.VierAICopyToClipboardWithHint(symbol);
                return true;
            }

            _ = Framework.RunOnTick(() => this.InsertTextIntoChat(symbol), delayTicks: 2);
            return true;
        }

        return false;
    }
}
