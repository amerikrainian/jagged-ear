using HarmonyLib;
using JaggedEar.Core;
using UnityEngine;
using UnityEngine.EventSystems;

namespace JaggedEar.Module.UI
{
    /// <summary>
    /// When active, our navigation owns the keyboard: the uGUI EventSystem stops sending navigation
    /// events and its selection is cleared, and the few keys the game reads itself are held back (the map's
    /// pan and zoom axes, the inspection toggle, Escape). Our own keys are polled through Unity's Input
    /// by key code, which this does not touch; nor is the mouse. Escape is the game's to act on through
    /// one back stack (<c>MenuController.ShouldGoBack</c>): <see cref="PressBack"/> presses it for us, so
    /// whatever the game would close is what closes. Fully reversible; a fresh EventSystem (each scene
    /// has its own) is noticed by a per-frame instance compare.
    /// </summary>
    public static class FocusMode
    {
        private static bool _active;
        private static EventSystem _applied; // the EventSystem instance the suppression was applied to
        private static int _backFrame = int.MinValue / 2;

        public static bool Active => _active;

        public static void Toggle() => Set(!_active);

        public static void Set(bool on)
        {
            if (on == _active) return;
            _active = on;
            if (on) Apply(EventSystem.current);
            else Release();
        }

        /// <summary>The game's Escape, heard by it on the next frame.</summary>
        public static void PressBack() => _backFrame = Time.frameCount + 1;

        private static bool BackPressed => Time.frameCount == _backFrame;

        public static void Tick()
        {
            if (!_active) return;
            var es = EventSystem.current;
            if (es != null && !ReferenceEquals(es, _applied)) Apply(es);
        }

        /// <summary>Module teardown. With <paramref name="restore"/> the game gets its navigation events
        /// back (a shutdown); without it only our state is dropped, because a newer generation has
        /// already taken over (a reload).</summary>
        public static void Shutdown(bool restore)
        {
            if (restore) Set(false);
            else _active = false;
        }

        private static void Apply(EventSystem es)
        {
            _applied = es;
            if (es == null) return;
            es.sendNavigationEvents = false;
            es.SetSelectedGameObject(null);
        }

        private static void Release()
        {
            var es = _applied != null ? _applied : EventSystem.current;
            _applied = null;
            if (es != null) es.sendNavigationEvents = true;
        }

        [HarmonyPatch(typeof(Handelabra.AndroidHelper), nameof(Handelabra.AndroidHelper.IsBackButtonPressed))]
        private static class BackPatch
        {
            private static bool Prefix(ref bool __result)
            {
                if (!_active) return true;
                __result = BackPressed;
                return false;
            }
        }

        [HarmonyPatch(typeof(UnityEngine.Input), nameof(UnityEngine.Input.GetAxis))]
        private static class AxisPatch
        {
            private static bool Prefix(string axisName, ref float __result)
            {
                if (!_active || (axisName != "MapHorizontal" && axisName != "MapVertical" && axisName != "Zoom")) return true;
                __result = 0f;
                return false;
            }
        }

        [HarmonyPatch(typeof(UnityEngine.Input), nameof(UnityEngine.Input.GetButtonDown))]
        private static class ButtonDownPatch
        {
            private static bool Prefix(string buttonName, ref bool __result) => Held(buttonName, ref __result);
        }

        [HarmonyPatch(typeof(UnityEngine.Input), nameof(UnityEngine.Input.GetButtonUp))]
        private static class ButtonUpPatch
        {
            private static bool Prefix(string buttonName, ref bool __result) => Held(buttonName, ref __result);
        }

        private static bool Held(string buttonName, ref bool result)
        {
            if (!_active || buttonName != "ToggleInspectionMode") return true;
            result = false;
            return false;
        }
    }
}
