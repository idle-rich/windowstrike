using System;
using System.Collections.Generic;

namespace WindowStrike.Desktop
{
    public enum DesktopFocusAction { None, Pause, Reclaim }

    /// <summary>Resolve focus only after a mouse press can be distinguished from a window drag.</summary>
    public struct DesktopFocusGesture
    {
        // Window capture runs at 10 Hz. Allow one more snapshot after a quick drag.
        private const float SettleSeconds = 0.16f;
        private const int ResizeMargin = 8;
        private long _target;
        private PixelRect _initial;
        private int _x, _y;
        private bool _dragged, _changed;
        private float _releaseUntil, _activationUntil;

        public bool Tracking { get; private set; }

        public void AwaitActivation(float now)
        {
            this = default;
            _activationUntil = now + 0.4f;
        }

        public DesktopFocusAction Sample(float now, bool active, bool pressed, bool held, bool dragEvent,
            int x, int y, IReadOnlyList<(long Id, PixelRect Bounds)> frames)
        {
            if (active)
                _activationUntil = 0;

            if (pressed || (held && !Tracking))
            {
                this = default;
                Tracking = true;
                _x = x;
                _y = y;
                for (int i = 0; i < frames.Count; ++i)
                {
                    var (id, bounds) = frames[i];
                    if (x < bounds.X - ResizeMargin || x >= bounds.Right + ResizeMargin
                        || y < bounds.Y - ResizeMargin || y >= bounds.Bottom + ResizeMargin)
                        continue;

                    _target = id;
                    _initial = bounds;
                    break;
                }
            }

            if (Tracking)
            {
                _dragged |= dragEvent || Math.Abs(x - _x) >= 4 || Math.Abs(y - _y) >= 4;
                if (!held)
                {
                    Tracking = false;
                    if (_dragged && _target != 0)
                        _releaseUntil = now + SettleSeconds;
                }
            }

            if (Tracking || now < _releaseUntil)
            {
                for (int i = 0; !_changed && i < frames.Count; ++i)
                    _changed = frames[i].Id == _target && frames[i].Bounds != _initial;

                // A click can deactivate the app on either mouse-down or mouse-up.
                if (held || active || !_changed)
                    return DesktopFocusAction.None;

                AwaitActivation(now);
                return DesktopFocusAction.Reclaim;
            }

            return active || now < _activationUntil ? DesktopFocusAction.None : DesktopFocusAction.Pause;
        }
    }
}
