// VierAI-fied (AI generated code): clipboard fallback when the native chat text input is not active.
//
// In "Keybind only" mode, opening the picker via "/qs" + Enter or the installer's Open button routes clicks to
// VierAIOwnerGameChat, but the native chat TextInput is no longer active right after Enter / clicking Open, so
// Plugin.InsertTextIntoChat would silently return and drop the click. This checks whether the native chat input is
// actually active and falls back to copying the symbol to the clipboard with a one-time hint.
using System;
using Dalamud.Bindings.ImGui;
using FFXIVClientStructs.FFXIV.Client.UI;

namespace QuickSymbols;

public sealed unsafe partial class Plugin
{
    private bool VierAINativeChatInputActive()
    {
        try
        {
            var chatUnit = GameGui.GetAddonByName(ChatLogAddonName);
            var chatLog = GameGui.GetAddonByName<AddonChatLog>(ChatLogAddonName);

            if (chatUnit.IsNull || !chatUnit.IsReady || !chatUnit.IsVisible || chatLog == null || chatLog->TextInput == null)
            {
                return false;
            }

            var textInput = chatLog->TextInput;
            return textInput->IsActive;
        }
        catch
        {
            return false;
        }
    }

    private void VierAICopyToClipboardWithHint(string symbol)
    {
        try
        {
            ImGui.SetClipboardText(symbol);
        }
        catch (Exception ex)
        {
            Log.Warning(ex, "Quick Symbols could not copy the symbol to the clipboard.");
            return;
        }

        if (!this.vierAIClipboardHintShown)
        {
            try
            {
                ChatGui.Print("[Quick Symbols] No chat input is active, so the symbol was copied to the clipboard. Click the chat box and paste with Ctrl+V.");
                this.vierAIClipboardHintShown = true;
            }
            catch
            {
                // Printing the hint is optional.
            }
        }
    }
}
