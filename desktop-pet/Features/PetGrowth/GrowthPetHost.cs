using System;
using System.Collections.Generic;
using System.Runtime.InteropServices;
using System.Windows;
using System.Windows.Automation;
using System.Windows.Controls;
using DesktopPet.PetGrowth;

namespace DesktopPet;

// The feature can be omitted without changing any character or chat settings.
internal sealed partial class PetWindow
{
    private FrameworkElement? _growthBadge;
    private string? _growthBadgeSkin;
    internal int DisplayedCareCard { get; private set; } = -1;
    private FrameworkElement? _growthDesk;
    internal string? DisplayedCareDesk { get; private set; }

    internal void SetGrowthDesk(string? skinId)
    {
        if (skinId != CurrentSkin.Id) skinId = null;
        if (_growthDesk != null && DisplayedCareDesk != skinId)
        {
            _character.Children.Remove(_growthDesk);
            _growthDesk = null;
            DisplayedCareDesk = null;
        }
        if (skinId == null) return;
        double size = Math.Clamp(Settings.Size * .25, 24, 64);
        if (_growthDesk == null)
        {
            var ornament = GrowthArt.Icon(skinId, "desk", size);
            ornament.HorizontalAlignment = HorizontalAlignment.Left;
            ornament.VerticalAlignment = VerticalAlignment.Bottom;
            ornament.Margin = new Thickness(-5, 0, 0, 2);
            AutomationProperties.SetName(ornament, PlayIdentity.For(skinId).Ornament);
            Panel.SetZIndex(ornament, 19);
            _character.Children.Add(ornament);
            _growthDesk = ornament;
            DisplayedCareDesk = skinId;
        }
        else if (_growthDesk.Width != size) _growthDesk.Width = _growthDesk.Height = size;
    }

    // Keep this decoration outside the renderer. It must not affect drag hit
    // testing, the feet anchor or switching between different scene players.
    internal void SetGrowthBadge(string? skinId, int card)
    {
        bool show = skinId != null && skinId == CurrentSkin.Id && card >= 0 && card < GrowthCollection.CardCount;
        if (_growthBadge != null && (!show || _growthBadgeSkin != skinId || DisplayedCareCard != card))
        {
            _character.Children.Remove(_growthBadge);
            _growthBadge = null;
            _growthBadgeSkin = null;
            DisplayedCareCard = -1;
        }
        if (!show || skinId == null) return;
        double size = Math.Clamp(Settings.Size * .18, 18, 44);
        if (_growthBadge == null)
        {
            var badge = GrowthArt.Icon(skinId, "card" + card, size);
            badge.HorizontalAlignment = HorizontalAlignment.Right;
            badge.VerticalAlignment = VerticalAlignment.Top;
            badge.Margin = new Thickness(0, 0, -5, 0);
            AutomationProperties.SetName(badge, GrowthTheme.For(skinId).Cards[card].Title);
            Panel.SetZIndex(badge, 20);
            _character.Children.Add(badge);
            _growthBadge = badge;
            _growthBadgeSkin = skinId;
            DisplayedCareCard = card;
        }
        else if (_growthBadge.Width != size) _growthBadge.Width = _growthBadge.Height = size;
    }

    internal IReadOnlyList<SkinInfo> GrowthSkins => _skins;
    internal GrowthSample GrowthSampleNow() => new(CurrentSkin.Id, Environment.TickCount64, DateTimeOffset.Now,
        CompanionSurfacesAvailable, IsChatBusy, _scenePolicy.HasRunningTasks ? LastTaskSample : null,
        Math.Max(30, Settings.RefreshSeconds * 3));

    internal bool CanShowCareReaction(string id, bool automatic)
    {
        if (!CompanionSurfacesAvailable || CurrentSkin.Id != id || _manualScene || PhysicalBehaviorBusy ||
            _menuOpen || _trayMenuOpen || _pointerPressed || IsSpeaking || _voiceInputActive || _voiceStudioActive ||
            _bubble.IsVisible || _celebrating || IsChatBusy || _resting ||
            (automatic && (IsCompanionOpen || _voice?.HasPendingSpeech == true || DisplayRenderingPaused ||
                !Settings.NotificationsEnabled || _timedFocus || !CareQuietTime.CanNotify())))
            return false;
        return true;
    }

    internal bool ShowCareReaction(string id, string line, string? expression, bool automatic)
    {
        if (!CanShowCareReaction(id, automatic)) return false;
        ShowSpeechBubble(line);
        if (expression != null && !WorkingPose && CanPlayPerformance(expression) && !DisplayRenderingPaused)
            ObserveRendererOperation(PreviewSceneCoreAsync(expression, llmOwned: false, clickOwned: true));
        return true;
    }
}

// Called only when a reminder is due. No window titles, input contents or images.
internal static class CareQuietTime
{
    [StructLayout(LayoutKind.Sequential)]
    private struct LastInput { internal uint Size, Time; }
    [DllImport("user32.dll")] private static extern bool GetLastInputInfo(ref LastInput info);
    [DllImport("user32.dll")] private static extern IntPtr GetForegroundWindow();
    [DllImport("shell32.dll")] private static extern int SHQueryUserNotificationState(out int state);
    internal static bool CanNotify()
    {
        try
        {
            var input = new LastInput { Size = (uint)Marshal.SizeOf<LastInput>() };
            if (!GetLastInputInfo(ref input) || unchecked((uint)Environment.TickCount - input.Time) < 4000 ||
                SHQueryUserNotificationState(out int mode) < 0 || mode != 5) return false;
            var hwnd = GetForegroundWindow();
            if (hwnd == IntPtr.Zero) return false;
            var r = NativeMethods.GetWindowBoundsPixels(hwnd);
            var screen = System.Windows.Forms.Screen.FromHandle(hwnd).Bounds;
            return r.Left > screen.Left + 2 || r.Top > screen.Top + 2 ||
                r.Right < screen.Right - 2 || r.Bottom < screen.Bottom - 2;
        }
        catch (Exception e) when (!GraphicsFailure.IsFatal(e)) { return false; }
    }
}
