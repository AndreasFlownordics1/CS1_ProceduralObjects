using System;
using ColossalFramework;
using ColossalFramework.UI;
using UnityEngine;

namespace CS1ProceduralObjects
{
    /// <summary>The small button that is always there. It opens the panel and can be dragged to another place.</summary>
    public sealed class OpenButton
    {
        public const string RootName = "CS1_ProceduralObjects_Open";
        /// <summary>The buttons of our other mods stand to the right of it.</summary>
        private const float Wide = 88, High = 32, FromRight = 720, FromTop = 16;
        /// <summary>In screen pixels. A click is seldom quite still.</summary>
        private const float Still = 8f;

        private readonly Controller _controller;
        private readonly UiKit _kit;
        private readonly UIButton _button;
        private bool _held, _dragged;
        private Vector3 _dragFrom, _dragStart, _settled;

        public OpenButton(Controller controller)
        {
            _controller = controller;
            _kit = UiKit.Shared;
            _button = _kit.Root<UIButton>(RootName, Wide, High);
            _kit.Style(_button, Text.OpenName, 13);
            _button.normalBgSprite = _button.hoveredBgSprite = _button.pressedBgSprite = _button.focusedBgSprite = UiKit.Box;
            _button.color = _button.focusedColor = UiKit.Ground;
            _button.hoveredColor = _button.pressedColor = UiKit.Raise;
            UiKit.Ink(_button, UiKit.Light);
            _kit.Inset(_button, 27, 0);
            _kit.Shape(_button, UiKit.Logo, UiKit.Accent, 7, (High - UiKit.IconSize) / 2, UiKit.IconSize, UiKit.IconSize);
            _button.eventMouseDown += delegate
            {
                // The game tells about every button of the mouse.
                if (!Input.GetMouseButton(0)) return;
                _dragFrom = Input.mousePosition;
                _dragStart = _button.relativePosition;
                _held = true;
                _dragged = false;
            };
            UiKit.OnClick(_button, delegate { if (!_dragged) _controller.Toggle(); });
            Refresh();
        }

        /// <summary>True when the player has chosen another resolution, or the sheet it is drawn from is gone.</summary>
        public bool Outdated { get { return _kit.Outdated || _kit.Atlas == null; } }

        /// <summary>Shows it as the settings say.</summary>
        public void Refresh()
        {
            Settings s = _controller.Settings;
            string key = _controller.Keys.Name(Command.Open);
            // Without a key the button is the only way in, so it stays.
            _button.isVisible = s.ShowButton || key == null;
            _button.tooltip = key != null ? string.Format(Text.OpenTip, key) : Text.OpenTipNoKey;
            Vector2 screen = UIView.GetAView().GetScreenResolution();
            if (!_held) _kit.Move(_button, s.HasButtonPosition ? new Vector2(s.ButtonX, s.ButtonY) : new Vector2(screen.x - FromRight, FromTop), screen);
        }

        /// <summary>Every frame, because the mouse can leave the button while it is dragged.</summary>
        public void Tick()
        {
            if (!_held)
            {
                if (!_button.isVisible || _button.transform.position == _settled) return;
                UiKit.Settle(_button);
                _settled = _button.transform.position;
                return;
            }
            Vector2 screen = UIView.GetAView().GetScreenResolution(), pixels = UiKit.ScreenSize;
            Vector3 moved = Input.mousePosition - _dragFrom;
            if (moved.sqrMagnitude > Still * Still) _dragged = true;
            if (_dragged) _kit.Move(_button, new Vector2(_dragStart.x + moved.x * screen.x / pixels.x, _dragStart.y - moved.y * screen.y / pixels.y), screen);
            if (Input.GetMouseButton(0)) return;
            _held = false;
            if (!_dragged) return;
            Settings s = _controller.Settings;
            s.HasButtonPosition = true;
            s.ButtonX = _button.relativePosition.x;
            s.ButtonY = _button.relativePosition.y;
            _controller.SaveSoon();
        }

        public void Destroy()
        {
            if (_button == null) return;
            _button.isVisible = false;
            UnityEngine.Object.Destroy(_button.gameObject);
        }
    }

    /// <summary>The keys that work in the whole city, also while the panel is closed.</summary>
    public static class Shortcuts
    {
        /// <summary>True while the player types a name or answers a question.</summary>
        public static bool Typing { get { return UIView.HasInputFocus() || UIView.HasModalInput(); } }

        /// <summary>Whether a key has gone down now, together with just those it needs.</summary>
        public static bool Pressed(Press p)
        {
            return !p.IsNone && Input.GetKeyDown(p.Key) && Held(KeyCode.LeftControl, KeyCode.RightControl) == p.Ctrl && Held(KeyCode.LeftShift, KeyCode.RightShift) == p.Shift && Held(KeyCode.LeftAlt, KeyCode.RightAlt) == p.Alt;
        }

        private static readonly string[] CameraKeys = { global::Settings.cameraMoveLeft, global::Settings.cameraMoveRight, global::Settings.cameraMoveForward, global::Settings.cameraMoveBackward };
        private static readonly InputKey[] UsualKeys = { DefaultSettings.cameraMoveLeft, DefaultSettings.cameraMoveRight, DefaultSettings.cameraMoveForward, DefaultSettings.cameraMoveBackward };

        /// <summary>Whether the player has given a key to the camera. The game would move the city with it all the same.</summary>
        public static bool MoveCamera(KeyCode key)
        {
            for (int i = 0; i < CameraKeys.Length; i++) if (new SavedInputKey(CameraKeys[i], global::Settings.gameSettingsFile, UsualKeys[i], true).Key == key) return true;
            return false;
        }

        private static bool Held(KeyCode a, KeyCode b) { return Input.GetKey(a) || Input.GetKey(b); }
    }
}
