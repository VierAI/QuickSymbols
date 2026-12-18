// VierAI-fied (AI generated code): IPC popup z-order maintenance, main viewport clamping, and OpenPicker toggle/debounce.
using System;
using System.Diagnostics;
using System.Numerics;
using Dalamud.Bindings.ImGui;

namespace QuickSymbols;

public sealed unsafe partial class Plugin
{
    private const double VierAIIpcOutsideCloseDebounceMs = 300.0;

    private string? vierAIIpcOutsideCloseOwner;
    private long vierAIIpcOutsideCloseAt;

    // VierAI-fied: focus the IPC popup only during its initial open raise frames, then keep it in front via
    // BringWindowToDisplayFront without stealing keyboard/input focus from the owning plugin.
    private void VierAIMaintainIpcPopupFront(string popupWindowName, Vector2 _)
    {
        if (!this.ipcPopupOpen)
        {
            this.ipcPopupRaiseFrames = 0;
            return;
        }

        if (this.ipcPopupRaiseFrames > 0)
        {
            ImGui.SetWindowFocus(popupWindowName);
            this.ipcPopupRaiseFrames--;
            return;
        }

        ImGuiP.BringWindowToDisplayFront(ImGuiP.GetCurrentWindow());
    }

    private static bool VierAIIsFinite(Vector2 value)
    {
        return float.IsFinite(value.X) && float.IsFinite(value.Y);
    }

    private static void VierAIGetMainViewportWorkArea(out Vector2 workPos, out Vector2 workSize)
    {
        try
        {
            var viewport = ImGui.GetMainViewport();
            if (!viewport.IsNull)
            {
                if (VierAIIsFinite(viewport.WorkPos) && VierAIIsFinite(viewport.WorkSize) && viewport.WorkSize.X > 0f && viewport.WorkSize.Y > 0f)
                {
                    workPos = viewport.WorkPos;
                    workSize = viewport.WorkSize;
                    return;
                }

                if (VierAIIsFinite(viewport.Pos) && VierAIIsFinite(viewport.Size) && viewport.Size.X > 0f && viewport.Size.Y > 0f)
                {
                    workPos = viewport.Pos;
                    workSize = viewport.Size;
                    return;
                }
            }
        }
        catch
        {
            // Fall back to DisplaySize if the main viewport is unavailable.
        }

        var displaySize = ImGui.GetIO().DisplaySize;
        if (VierAIIsFinite(displaySize) && displaySize.X > 0f && displaySize.Y > 0f)
        {
            workPos = Vector2.Zero;
            workSize = displaySize;
            return;
        }

        workPos = Vector2.Zero;
        workSize = Vector2.Zero;
    }

    private static float VierAIClampAxis(float value, float itemSize, float areaStart, float areaSize, float margin)
    {
        var safeAreaStart = float.IsFinite(areaStart) ? areaStart : 0f;
        if (!float.IsFinite(areaSize) || areaSize <= 0f)
        {
            return safeAreaStart;
        }

        var safeItemSize = float.IsFinite(itemSize) && itemSize > 0f ? itemSize : 0f;
        if (safeItemSize >= areaSize)
        {
            return safeAreaStart;
        }

        var safeValue = float.IsFinite(value)
            ? value
            : safeAreaStart + (areaSize - safeItemSize) * 0.5f;

        var min = safeAreaStart + margin;
        var max = safeAreaStart + areaSize - safeItemSize - margin;
        if (max < min)
        {
            return Math.Clamp(safeValue, safeAreaStart, safeAreaStart + areaSize - safeItemSize);
        }

        return Math.Clamp(safeValue, min, max);
    }

    private static Vector2 VierAIClampToMainViewport(Vector2 position, Vector2 size, float scale)
    {
        VierAIGetMainViewportWorkArea(out var workPos, out var workSize);
        var safeScale = float.IsFinite(scale) && scale > 0f ? scale : 1f;
        var margin = 8f * safeScale;
        return new Vector2(
            VierAIClampAxis(position.X, size.X, workPos.X, workSize.X, margin),
            VierAIClampAxis(position.Y, size.Y, workPos.Y, workSize.Y, margin));
    }

    private static Vector2 VierAIResolveIpcPopupAnchorPos(Vector2 anchorSize, float scale)
    {
        VierAIGetMainViewportWorkArea(out var workPos, out var workSize);
        var mousePos = ImGui.GetIO().MousePos;
        var invalidMouse = !VierAIIsFinite(mousePos)
                           || mousePos.X <= -1e5f
                           || mousePos.Y <= -1e5f
                           || (workSize.X > 0f && (mousePos.X < workPos.X || mousePos.X > workPos.X + workSize.X))
                           || (workSize.Y > 0f && (mousePos.Y < workPos.Y || mousePos.Y > workPos.Y + workSize.Y));
        if (invalidMouse)
        {
            mousePos = workPos + workSize * 0.5f;
        }

        var safeScale = float.IsFinite(scale) && scale > 0f ? scale : 1f;
        return VierAIClampToMainViewport(mousePos + new Vector2(12f * safeScale, 12f * safeScale), anchorSize, safeScale);
    }

    private void VierAIOnIpcPopupClosed(bool byOutsideClick)
    {
        if (byOutsideClick && !string.IsNullOrWhiteSpace(this.ipcPopupOwner))
        {
            this.vierAIIpcOutsideCloseOwner = this.ipcPopupOwner;
            this.vierAIIpcOutsideCloseAt = Stopwatch.GetTimestamp();
        }
        else
        {
            this.vierAIIpcOutsideCloseOwner = null;
            this.vierAIIpcOutsideCloseAt = 0;
        }

        this.ipcPopupOwner = null;
        this.ipcPopupRaiseFrames = 0;
    }

    private bool VierAIWasRecentlyClosedByOutsideClick(string owner)
    {
        if (this.vierAIIpcOutsideCloseOwner != owner || this.vierAIIpcOutsideCloseAt == 0)
        {
            return false;
        }

        var elapsedMs = (Stopwatch.GetTimestamp() - this.vierAIIpcOutsideCloseAt) * 1000.0 / Stopwatch.Frequency;
        return elapsedMs >= 0.0 && elapsedMs <= VierAIIpcOutsideCloseDebounceMs;
    }

    private bool VierAIOpenPickerFromIpcToggle(string owner)
    {
        if (string.IsNullOrWhiteSpace(owner))
        {
            return false;
        }

        owner = owner.Trim();
        if (string.IsNullOrWhiteSpace(owner))
        {
            return false;
        }

        if (!this.ipcPopupOpen && this.ipcPopupOwner != null)
        {
            this.ipcPopupOwner = null;
            this.ipcPopupRaiseFrames = 0;
        }

        if (this.ipcPopupOpen && this.ipcPopupOwner == owner)
        {
            this.ipcPopupOpen = false;
            this.ipcPopupOwner = null;
            this.ipcPopupRaiseFrames = 0;
            this.vierAIIpcOutsideCloseOwner = null;
            this.vierAIIpcOutsideCloseAt = 0;
            return true;
        }

        if (this.VierAIWasRecentlyClosedByOutsideClick(owner))
        {
            this.vierAIIpcOutsideCloseOwner = null;
            this.vierAIIpcOutsideCloseAt = 0;
            return true;
        }

        this.vierAIIpcOutsideCloseOwner = null;
        this.vierAIIpcOutsideCloseAt = 0;
        return this.OpenPickerFromIpc(owner);
    }
}
