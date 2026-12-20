// SPDX-License-Identifier: GPL-3.0-or-later
// Turns controller buttons and sticks into the game's keyboard and mouse input, so that the game
// stays in keyboard and mouse mode.
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.InputSystem;
using UnityEngine.InputSystem.Controls;
using UnityEngine.InputSystem.LowLevel;

namespace PlanetCrafterVR
{
    // Button source: OpenXR or OpenVR / SteamVR, with the same action names.
    internal interface IVrInput
    {
        bool Ready { get; }
        void Update();
        bool GetButton(string action);
        Vector2 GetAxis(string action);
    }

    internal class VrButtons
    {
        private class Binding
        {
            public string Action, Target; // Target is MouseLeft, MouseRight or the name of a Key
            public bool IsTrigger, WasDown;
        }

        private const string MouseLeft = "mouse/left", MouseRight = "mouse/right";
        private const float LongPress = 0.6f, RecenterHold = 0.8f, ClickDropout = 0.3f;
        private static readonly string[] moveKeys = { "W", "S", "A", "D" };

        private readonly IVrInput vr;
        private readonly List<Binding> bindings = new List<Binding>();
        private readonly List<string> toRelease = new List<string>();
        private readonly bool[] moveDown = new bool[4];
        private bool bDown, bLongFired, bothDown, recenterFired;
        private float bSince, bothSince, leftClickSeen = -10f, rightClickSeen = -10f;
        private bool runOn, runClickDown, runClickCombo, shiftDown, ctrlDown;
        private bool scrollReady = true, snapReady = true;

        internal VrButtons()
        {
            if (Plugin.UseOpenXr) vr = new OpenXrInput(); else vr = new OpenVrInput();
            Plugin.Patch(HarmonyLib.AccessTools.TypeByName("SpaceCraft.PlayerInputDispatcher"), "IsPressingAccessibilityKey",
                typeof(VrButtons), null, "ModifierPostfix");
            bool left = Settings.LeftHanded.Value;
            Add(left ? "LT" : "RT", true, MouseLeft);   // mine, interact, build
            Add(left ? "RT" : "LT", true, MouseRight);  // cancel
            Add("A", false, "Space");                   // jump
            Add("X", false, "F");                       // flashlight
            Add("Y", false, "Q");                       // construction menu
        }

        private void Add(string action, bool trigger, string target)
        {
            bindings.Add(new Binding { Action = action, IsTrigger = trigger, Target = target });
        }

        internal void Update()
        {
            for (int i = 0; i < toRelease.Count; i++) Press(toRelease[i], false);
            toRelease.Clear();
            vr.Update();
            if (vr.Ready)
            {
                for (int i = 0; i < bindings.Count; i++)
                {
                    Binding b = bindings[i];
                    bool down = b.IsTrigger ? vr.GetAxis(b.Action).x > 0.5f : vr.GetButton(b.Action);
                    if (down == b.WasDown) continue;
                    b.WasDown = down;
                    Press(b.Target, down);
                }
                UpdateB();
                UpdateRecenter();
                UpdateRun();
                UpdateBuildMultiple();
                UpdateSticks();
            }
            Flush();
        }

        internal void ReleaseAll()
        {
            for (int i = 0; i < bindings.Count; i++)
            {
                if (!bindings[i].WasDown) continue;
                bindings[i].WasDown = false;
                Press(bindings[i].Target, false);
            }
            ReleaseMove();
            if (shiftDown) { shiftDown = false; Press("LeftShift", false); }
            if (ctrlDown) { ctrlDown = false; Press("LeftCtrl", false); }
            modifierHeld = false;
            runOn = false;
            Flush();
        }

        private void Tap(string key)
        {
            Press(key, true);
            toRelease.Add(key);
        }

        // B: short press opens the inventory (Tab), long press opens the pause menu (Escape).
        private void UpdateB()
        {
            bool down = vr.GetButton("B");
            if (down && !bDown) { bSince = Time.unscaledTime; bLongFired = false; }
            if (down && !bLongFired && Time.unscaledTime - bSince > LongPress) { bLongFired = true; Tap("Escape"); }
            if (!down && bDown && !bLongFired) Tap("Tab");
            bDown = down;
        }

        // Both sticks held down recenter the view. Each click may drop out briefly without resetting
        // the timer, because it is hard to keep two sticks firmly pressed at the same time.
        private void UpdateRecenter()
        {
            float now = Time.unscaledTime;
            bool l = vr.GetButton("StickLeftClick"), r = vr.GetButton("StickRightClick");
            if (l) leftClickSeen = now;
            if (r) rightClickSeen = now;
            bool down = now - leftClickSeen < ClickDropout && now - rightClickSeen < ClickDropout;
            if (down && !bothDown) { bothSince = now; recenterFired = false; }
            if (down && !recenterFired && now - bothSince > RecenterHold)
            {
                recenterFired = true;
                ViewRotation.Recenter();
            }
            bothDown = down;
        }
        // Left stick click runs (Shift). Paused in menus, where Shift changes what a click does.
        private void UpdateRun()
        {
            bool playing = Cursor.lockState == CursorLockMode.Locked;
            bool click = vr.GetButton("StickLeftClick");
            bool want;
            if (Settings.RunToggle.Value)
            {
                if (click && !runClickDown) runClickCombo = false;
                if (click && vr.GetButton("StickRightClick")) runClickCombo = true; // recentering, not running
                if (!click && runClickDown && !runClickCombo && playing) runOn = !runOn;
                want = runOn && playing;
            }
            else { runOn = false; want = click; }
            runClickDown = click;
            // Unity releases all keys when the window loses focus, so press again if needed.
            bool lost = want && shiftDown && Keyboard.current != null && !Keyboard.current.leftShiftKey.isPressed;
            if (want != shiftDown || lost) Press("LeftShift", want);
            shiftDown = want;
        }

        // Grip of the trigger hand held (the other grip is free): Ctrl held, so that the game keeps the same object to build after placing it.
        private void UpdateBuildMultiple()
        {
            float grip = vr.GetAxis(Settings.LeftHanded.Value ? "GripLeft" : "GripRight").x;
            bool want = Settings.GripBuildMultiple.Value && grip > (ctrlDown ? 0.3f : 0.5f);
            bool lost = want && ctrlDown && Keyboard.current != null && !Keyboard.current.leftCtrlKey.isPressed;
            if (want != ctrlDown || lost) Press("LeftCtrl", want);
            ctrlDown = want;
            modifierHeld = want;
        }

        // The game asks here whether Ctrl is held: building again, moving all items of a kind, crafting
        // again. Answering directly does not depend on the simulated key or on the window focus.
        private static bool modifierHeld;

        private static void ModifierPostfix(ref bool __result)
        {
            if (modifierHeld) __result = true;
        }

        private void UpdateSticks()
        {
            if (!Settings.UseSticks.Value) { ReleaseMove(); return; }
            Vector2 move = vr.GetAxis("StickLeft");
            Vector2 turn = vr.GetAxis("StickRight");

            SetMove(0, move.y);
            SetMove(1, -move.y);
            SetMove(2, -move.x);
            SetMove(3, move.x);

            float ax = Mathf.Abs(turn.x), ay = Mathf.Abs(turn.y);
            if (Settings.SnapTurn.Value)
            {
                if (snapReady && ax > 0.7f)
                {
                    snapReady = false;
                    AddMouseDelta(Mathf.Sign(turn.x) * Settings.SnapTurnSize.Value);
                }
                else if (ax < 0.3f) snapReady = true;
            }
            else if (ax > 0.15f)
                AddMouseDelta((ax - 0.15f) / 0.85f * Mathf.Sign(turn.x) * Settings.SmoothTurnSpeed.Value * Time.unscaledDeltaTime);

            // Up and down: mouse wheel (tool mode, rotation of the object to build).
            if (scrollReady && ay > 0.7f && ay > ax)
            {
                scrollReady = false;
                pendingScroll += Mathf.Sign(turn.y) * 120f;
                mouseDirty = true;
                GameTweaks.StickScrollFrame = Time.frameCount;
            }
            else if (ay < 0.3f) scrollReady = true;
        }

        private void SetMove(int i, float v)
        {
            bool want = v > (moveDown[i] ? 0.3f : 0.5f);
            if (want == moveDown[i]) return;
            moveDown[i] = want;
            Press(moveKeys[i], want);
        }

        private void ReleaseMove()
        {
            for (int i = 0; i < 4; i++)
                if (moveDown[i]) { moveDown[i] = false; Press(moveKeys[i], false); }
        }

        // A state event holds the COMPLETE state of a device. Two events in one frame would undo each
        // other and leave keys stuck, so all changes of a frame go into one event per device.
        private readonly Dictionary<string, bool> pendingKeys = new Dictionary<string, bool>();
        private readonly Dictionary<string, bool> pendingMouse = new Dictionary<string, bool>();
        private float pendingDelta, pendingScroll;
        private bool mouseDirty;

        private void Press(string target, bool down)
        {
            if (target == MouseLeft || target == MouseRight) { pendingMouse[target] = down; mouseDirty = true; }
            else pendingKeys[target] = down;
        }

        private void AddMouseDelta(float x) { pendingDelta += x; mouseDirty = true; }

        private void Flush()
        {
            try
            {
                InputEventPtr e;
                Keyboard kb = Keyboard.current;
                if (pendingKeys.Count > 0 && kb != null)
                    using (StateEvent.From(kb, out e))
                    {
                        foreach (KeyValuePair<string, bool> p in pendingKeys)
                            kb[(Key)System.Enum.Parse(typeof(Key), p.Key)].WriteValueIntoEvent(p.Value ? 1f : 0f, e);
                        InputSystem.QueueEvent(e);
                    }
                Mouse mouse = Mouse.current;
                if (mouseDirty && mouse != null)
                    using (StateEvent.From(mouse, out e))
                    {
                        foreach (KeyValuePair<string, bool> p in pendingMouse)
                            (p.Key == MouseLeft ? mouse.leftButton : mouse.rightButton).WriteValueIntoEvent(p.Value ? 1f : 0f, e);
                        mouse.delta.WriteValueIntoEvent(new Vector2(pendingDelta, 0f), e);
                        mouse.scroll.WriteValueIntoEvent(new Vector2(0f, pendingScroll), e);
                        InputSystem.QueueEvent(e);
                    }
            }
            catch (System.Exception ex) { Plugin.Log.LogWarning("Could not send input: " + ex.Message); }
            pendingKeys.Clear();
            pendingMouse.Clear();
            pendingDelta = 0f;
            pendingScroll = 0f;
            mouseDirty = false;
        }
    }
}
