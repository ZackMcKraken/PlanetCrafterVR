// SPDX-License-Identifier: GPL-3.0-or-later
// The F5 settings window (BepInExConfigManager): opens without clicking in the game window first, fills
// the screen, and pauses the game controls, which would otherwise react to the mouse behind it.
using System;
using System.Reflection;
using System.Runtime.InteropServices;
using BepInEx.Bootstrap;
using BepInEx.Configuration;
using HarmonyLib;
using UnityEngine;
using UnityEngine.XR;

namespace PlanetCrafterVR
{
    internal class ConfigWindow
    {
        private const string ManagerGuid = "com.sinai.BepInExConfigManager";
        private const float Margin = 0.02f;   // part of the screen left free on each side
        private const float WornDelay = 5f;   // seconds without any head movement: headset not worn

        // Is the window open? Refreshed once per frame.
        internal static bool Open { get; private set; }

        private bool searched, keyWasDown, errorLogged;
        private PropertyInfo showMenu, instance;
        private ConfigEntry<KeyCode> toggleKey;
        private int layoutFrames;
        private bool wanted;
        private float keepUntil;
        private Vector3 headPos;
        private Quaternion headRot = Quaternion.identity;
        private float headMovedAt = -100f;

        internal ConfigWindow()
        {
            Plugin.Patch(AccessTools.TypeByName("SpaceCraft.PlayerLookable"), "UpdateRotation", typeof(ConfigWindow), "LookPrefix", null);
            Plugin.Patch(AccessTools.TypeByName("SpaceCraft.PlayerCanAct"), "GetCanMove", typeof(ConfigWindow), null, "CanMovePostfix");
        }

        private static bool LookPrefix() { return !(Open && Settings.SettingsWindowFixes.Value); }

        private static void CanMovePostfix(ref bool __result)
        {
            if (Open && Settings.SettingsWindowFixes.Value) __result = false;
        }

        internal void Update()
        {
            try
            {
                if (!searched) Search();
                if (showMenu == null) { Open = false; return; }
                bool open = (bool)showMenu.GetValue(null, null);
                if (Settings.SettingsWindowFixes.Value)
                {
                    open = OpenWithoutFocus(open);
                    // Twice, because the first layout of the window may happen after it opens.
                    if (open && !Open) layoutFrames = 2;
                    if (open && layoutFrames > 0) { layoutFrames--; FillScreen(); }
                }
                Open = open;
            }
            catch (Exception e)
            {
                if (!errorLogged) { errorLogged = true; Plugin.Log.LogWarning("Settings window: " + e.Message); }
            }
        }

        private void Search()
        {
            searched = true;
            if (!Chainloader.PluginInfos.ContainsKey(ManagerGuid)) return;
            Type ui = AccessTools.TypeByName("ConfigManager.UI.UIManager");
            if (ui == null) return;
            instance = AccessTools.Property(ui, "Instance");
            PropertyInfo p = AccessTools.Property(ui, "ShowMenu");
            MethodInfo get = p != null ? p.GetGetMethod(true) : null;
            if (get != null && get.IsStatic) showMenu = p;
            FieldInfo key = AccessTools.Field(AccessTools.TypeByName("ConfigManager.ConfigManager"), "Main_Menu_Toggle");
            if (key != null) toggleKey = key.GetValue(null) as ConfigEntry<KeyCode>;
        }

        // Windows only sends keys to the window with the focus, which is often not the game in VR. The key
        // is read directly in that case, only while the headset is worn: F5 is also used on the desktop.
        private bool OpenWithoutFocus(bool open)
        {
            UpdateHeadMoved();
            int vk = toggleKey != null && toggleKey.Value >= KeyCode.F1 && toggleKey.Value <= KeyCode.F15
                ? 0x70 + (int)(toggleKey.Value - KeyCode.F1) : 0;
            bool down = vk != 0 && (GetAsyncKeyState(vk) & 0x8000) != 0;
            bool pressed = down && !keyWasDown;
            keyWasDown = down;
            float now = Time.unscaledTime;
            if (pressed && !Application.isFocused && now - headMovedAt < WornDelay)
            {
                wanted = !open;
                keepUntil = now + 0.3f;
                bool focused = TakeFocus();
                Plugin.Log.LogInfo("Settings key pressed without focus, game window activated: " + focused);
            }
            else if (now >= keepUntil) return open;
            else if (down) keepUntil = now + 0.3f;
            // The settings window may see the same key press once the game has the focus. Ignore that.
            if (open != wanted) showMenu.SetValue(null, wanted, null);
            return wanted;
        }

        private void UpdateHeadMoved()
        {
            InputDevice head = InputDevices.GetDeviceAtXRNode(XRNode.Head);
            Vector3 p; Quaternion r;
            if (!head.isValid || !head.TryGetFeatureValue(CommonUsages.devicePosition, out p)
                || !head.TryGetFeatureValue(CommonUsages.deviceRotation, out r)) return;
            if ((p - headPos).magnitude < 0.005f && Quaternion.Angle(r, headRot) < 1f) return;
            headPos = p;
            headRot = r;
            headMovedAt = Time.unscaledTime;
        }

        private void FillScreen()
        {
            object panel = instance != null ? instance.GetValue(null, null) : null;
            if (panel == null) return;
            RectTransform rect = Get(panel, "Rect") as RectTransform;
            RectTransform root = Get(Get(panel, "Owner"), "RootRect") as RectTransform;
            RectTransform parent = rect != null ? rect.parent as RectTransform : null;
            if (root == null || parent == null || parent.rect.width <= 0f || parent.rect.height <= 0f) return;
            rect.anchorMin = ToAnchor(root, parent, Margin);
            rect.anchorMax = ToAnchor(root, parent, 1f - Margin);
            rect.offsetMin = Vector2.zero;
            rect.offsetMax = Vector2.zero;
            // Tells the window where its edges are now, for resizing with the mouse.
            object dragger = Get(panel, "Dragger");
            MethodInfo end = dragger != null ? AccessTools.Method(dragger.GetType(), "OnEndResize") : null;
            if (end != null) end.Invoke(dragger, null);
        }

        private static Vector2 ToAnchor(RectTransform root, RectTransform parent, float t)
        {
            Rect r = root.rect, p = parent.rect;
            Vector3 local = parent.InverseTransformPoint(root.TransformPoint(
                new Vector3(r.xMin + r.width * t, r.yMin + r.height * t, 0f)));
            return new Vector2((local.x - p.xMin) / p.width, (local.y - p.yMin) / p.height);
        }

        private static object Get(object o, string property)
        {
            PropertyInfo p = o != null ? AccessTools.Property(o.GetType(), property) : null;
            return p != null ? p.GetValue(o, null) : null;
        }

        private static bool TakeFocus()
        {
            IntPtr window = IntPtr.Zero;
            uint pid, self = GetCurrentProcessId();
            while ((window = FindWindowEx(IntPtr.Zero, window, "UnityWndClass", null)) != IntPtr.Zero)
            {
                GetWindowThreadProcessId(window, out pid);
                if (pid == self) break;
            }
            if (window == IntPtr.Zero) return false;
            if (IsIconic(window)) ShowWindow(window, 9); // restore
            // Windows only lets the program that sent the last input change the active window, so send
            // a mouse event that does nothing.
            mouse_event(1, 0, 0, 0, UIntPtr.Zero);
            SetForegroundWindow(window);
            return GetForegroundWindow() == window;
        }

        [DllImport("user32.dll")] private static extern short GetAsyncKeyState(int key);
        [DllImport("user32.dll", CharSet = CharSet.Unicode)] private static extern IntPtr FindWindowEx(IntPtr parent, IntPtr after, string className, string title);
        [DllImport("user32.dll")] private static extern uint GetWindowThreadProcessId(IntPtr window, out uint pid);
        [DllImport("user32.dll")] private static extern bool IsIconic(IntPtr window);
        [DllImport("user32.dll")] private static extern bool ShowWindow(IntPtr window, int command);
        [DllImport("user32.dll")] private static extern bool SetForegroundWindow(IntPtr window);
        [DllImport("user32.dll")] private static extern IntPtr GetForegroundWindow();
        [DllImport("user32.dll")] private static extern void mouse_event(uint flags, int x, int y, uint data, UIntPtr extra);
        [DllImport("kernel32.dll")] private static extern uint GetCurrentProcessId();
    }
}