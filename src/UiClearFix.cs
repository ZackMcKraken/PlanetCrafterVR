// SPDX-License-Identifier: GPL-3.0-or-later
// UUVR clears the screen with an empty camera, then copies the screen to its menu panel. When going
// back to the main menu, the game disables every camera, including that one, and menus then pile up
// on top of each other. This turns the camera back on.
using System;
using System.Reflection;
using HarmonyLib;
using UnityEngine;

namespace PlanetCrafterVR
{
    internal class UiClearFix
    {
        private readonly Type type = AccessTools.TypeByName("Uuvr.VrUi.PatchModes.ScreenMirrorPatchMode");
        private readonly FieldInfo field;
        private Behaviour mirror;
        private Camera cam;
        private float nextSearch;

        internal UiClearFix()
        {
            field = type != null ? AccessTools.Field(type, "_clearCamera") : null;
            if (field == null) Plugin.Log.LogWarning("UUVR clear camera not found.");
        }

        internal void Update()
        {
            if (field == null) return;
            if (cam == null)
            {
                if (Time.unscaledTime < nextSearch) return;
                nextSearch = Time.unscaledTime + 5f;
                mirror = UnityEngine.Object.FindObjectOfType(type) as Behaviour;
                if (mirror != null) cam = field.GetValue(mirror) as Camera;
                if (cam == null) return;
            }
            if (!cam.enabled && mirror != null && mirror.isActiveAndEnabled) cam.enabled = true;
        }
    }
}
