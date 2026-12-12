using System;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Media;
using System.Windows.Threading;
using DesktopPet.PetGrowth;

namespace DesktopPet;

internal sealed partial class PetWindow
{
    private LifeLayer? _life;
    private SceneAnimationView? _lifeBase;
    private DispatcherTimer? _lifeTimer;
    internal LifeAct? CareAnimation => _life?.Scene.Act;

    private bool IdleForLife(string id) =>
        !_closed && IsVisible && CurrentSkin.Id == id && CompanionSurfacesAvailable && !DisplayRenderingPaused &&
        !IsSceneLoading && UsesBuiltInScenes && _sceneActive && _scene != null && _sceneAction == "idle" &&
        !(_manualScene || _celebrating || _pointerPressed || PhysicalBehaviorBusy || WorkingPose ||
            _movement?.State == "walk" || _movement?.State == "walking");

    internal void SyncCareRest(GrowthProfile? profile, bool napping)
    {
        if (profile == null || (_life != null && (_life.Scene.Skin != profile.SkinId ||
            (_life.Scene.Act == LifeAct.Nap) != napping))) EndCareLife();
        if (profile != null && napping && _life == null && IdleForLife(profile.SkinId))
            TryCareLife(profile, new RoomScene(profile.SkinId, LifeAct.Nap, Ambient: true));
    }

    // A transparent WPF layer uses the existing character viewport and foot
    // geometry. The scene player keeps its playback state and never receives
    // a fabricated task, input event or performance request.
    internal bool TryCareLife(GrowthProfile profile, RoomScene scene)
    {
        if (!IdleForLife(profile.SkinId) || scene.Skin != profile.SkinId || scene.Guest != null) return false;
        EndCareLife();
        if (_scene?.OpacityMask != null) return false;
        try
        {
            _ = RoomFrames.Get(scene.Skin, "idle", 0);
            var layer = new LifeLayer(scene, _builtInContactGeometry?.Foot.Y ?? .904);
            Panel.SetZIndex(layer, 16);
            _life = layer;
            _lifeBase = _scene!;
            _character.Children.Add(layer);
            _lifeBase.OpacityMask = Brushes.Transparent;
            if (_lifeTimer == null)
            {
                _lifeTimer = new DispatcherTimer(DispatcherPriority.Background, Dispatcher);
                _lifeTimer.Tick += AdvanceCareLife;
            }
            _lifeTimer.Interval = TimeSpan.FromMilliseconds(33);
            _lifeTimer.Start();
            return true;
        }
        catch (Exception e) when (!GraphicsFailure.IsFatal(e)) { EndCareLife(); return false; }
    }

    private void AdvanceCareLife(object? sender, EventArgs args)
    {
        if (_life == null || _life.Failed || _scene != _lifeBase || _life.Scene.Done ||
            !IdleForLife(_life.Scene.Skin) || (_life.Scene.Act == LifeAct.Nap && !_resting))
        {
            EndCareLife();
            return;
        }
        if (_life.Scene.Act == LifeAct.Nap && _life.Scene.Time > 1.2 && _lifeTimer!.Interval.TotalMilliseconds < 80)
            _lifeTimer.Interval = TimeSpan.FromMilliseconds(100);
        _life.InvalidateVisual();
    }

    internal void EndCareLife()
    {
        _lifeTimer?.Stop();
        if (_lifeBase?.OpacityMask == Brushes.Transparent) _lifeBase.OpacityMask = null;
        _lifeBase = null;
        if (_life != null) _character.Children.Remove(_life);
        _life = null;
    }

    private sealed class LifeLayer : FrameworkElement
    {
        internal RoomScene Scene { get; }
        internal bool Failed { get; private set; }
        private readonly double _floor;
        internal LifeLayer(RoomScene scene, double floor)
        {
            Scene = scene;
            _floor = floor;
            IsHitTestVisible = false;
        }
        protected override void OnRender(DrawingContext dc)
        {
            if (Failed) return;
            double w = Math.Min(ActualWidth, ActualHeight);
            double origin = ActualHeight - w + w * (_floor - 130.0 / 144);
            dc.PushTransform(new MatrixTransform(w / 144, 0, 0, w / 144, (ActualWidth - w) / 2, origin));
            try { RoomPaint.Solo(dc, Scene, Scene.Time); }
            catch (Exception e) when (!GraphicsFailure.IsFatal(e)) { Failed = true; }
            dc.Pop();
        }
    }
}
