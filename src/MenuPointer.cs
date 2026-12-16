// SPDX-License-Identifier: GPL-3.0-or-later
// Points at menus with the controller. UUVR shows a copy of the screen on a panel in the world. The
// point hit by the laser on that panel is converted to a screen position for the mouse cursor.
// A dot, updated right before rendering, replaces the mouse arrow, which lags a few frames behind.
using System;
using System.Reflection;
using BepInEx;
using BepInEx.Bootstrap;
using HarmonyLib;
using UnityEngine;
using Mouse = UnityEngine.InputSystem.Mouse;

namespace PlanetCrafterVR
{
    internal class MenuPointer
    {
        private const string ConfigManagerGuid = "com.sinai.BepInExConfigManager";
        private static bool dotVisible;
        private static Texture2D blankCursor;

        private readonly Type managerType = AccessTools.TypeByName("Uuvr.VrUi.VrUiManager");
        private Transform panel;
        private float nextSearch;
        private int activeFrame = -10;
        private GameObject dot, backdrop;
        private Material backdropMaterial;
        private Vector2 smooth;
        private bool smoothValid, errorLogged;
        private Vector2 lastScreen = new Vector2(-1f, -1f);
        private bool configManagerSearched;
        private PropertyInfo configManagerOpen;

        internal MenuPointer()
        {
            if (managerType == null) Plugin.Log.LogWarning("UUVR menu panel not found: pointing at menus disabled.");
            Plugin.Patch(AccessTools.TypeByName("Uuvr.VrUi.VrUiCursor"), "Update", typeof(MenuPointer), "CursorPrefix", null);
            Application.onBeforeRender += OnBeforeRender;
        }

        internal void Update()
        {
            bool menuOpen = Cursor.lockState != CursorLockMode.Locked;
            if (menuOpen && panel == null) FindPanel();
            bool panelVisible = menuOpen && panel != null && panel.gameObject.activeInHierarchy;
            UpdateBackdrop(panelVisible && Settings.MenuBackdrop.Value);
            if (!panelVisible || !Settings.MenuPointer.Value) return;
            if (ConfigManagerOpen()) return; // leave the real mouse alone in the F5 window
            Vector3 o, d;
            if (HandAim.TryGetRay(out o, out d)) activeFrame = Time.frameCount; // continued in OnBeforeRender
        }

        private void FindPanel()
        {
            if (managerType == null || Time.unscaledTime < nextSearch) return;
            nextSearch = Time.unscaledTime + 2f;
            UnityEngine.Object manager = UnityEngine.Object.FindObjectOfType(managerType);
            FieldInfo f = AccessTools.Field(managerType, "_vrUiQuad");
            GameObject quad = manager != null && f != null ? f.GetValue(manager) as GameObject : null;
            if (quad != null) panel = quad.transform;
        }

        [BeforeRenderOrder(20000)] // after UUVR has moved its panel
        private void OnBeforeRender()
        {
            try
            {
                Vector3 o, d; Vector2 uv;
                if (activeFrame != Time.frameCount || panel == null
                    || !HandAim.TryGetFreshRay(out o, out d) || !Hit(o, d, out uv)) { HideDot(); return; }
                uv = Smooth(uv);
                Vector3 p = panel.TransformPoint(new Vector3(uv.x - 0.5f, 0.5f - uv.y, 0f));
                if (Settings.MenuDot.Value) ShowDot(p);
                else { dotVisible = false; if (dot != null) dot.SetActive(false); }
                HandAim.SetLaserEnd(o, p);
                MoveCursor(uv);
            }
            catch (Exception e)
            {
                HideDot();
                if (!errorLogged) { errorLogged = true; Plugin.Log.LogWarning("Menu pointer: " + e.Message); }
            }
        }

        // Position on the panel, from 0 to 1. The height of UUVR's panel is negative, hence the flip.
        private bool Hit(Vector3 o, Vector3 d, out Vector2 uv)
        {
            uv = Vector2.zero;
            float dist;
            if (!new Plane(panel.forward, panel.position).Raycast(new Ray(o, d), out dist)) return false;
            Vector3 local = panel.InverseTransformPoint(o + d * dist);
            uv = new Vector2(local.x + 0.5f, 0.5f - local.y);
            return uv.x >= 0f && uv.x <= 1f && uv.y >= 0f && uv.y <= 1f;
        }

        // Strong when the hand is almost still, almost none when it moves fast.
        private Vector2 Smooth(Vector2 uv)
        {
            float s = Mathf.Clamp01(Settings.MenuSmoothing.Value);
            float dt = Mathf.Clamp(Time.unscaledDeltaTime, 0.001f, 0.1f);
            if (!smoothValid || s <= 0f) { smooth = uv; smoothValid = true; return uv; }
            float speed = (uv - smooth).magnitude / dt;
            float cutoff = Mathf.Lerp(12f, 2f, s) + 20f * speed;
            smooth = Vector2.Lerp(smooth, uv, 1f - Mathf.Exp(-2f * Mathf.PI * cutoff * dt));
            return smooth;
        }

        private void MoveCursor(Vector2 uv)
        {
            Vector2 pos = new Vector2(uv.x * Screen.width, uv.y * Screen.height);
            if ((pos - lastScreen).sqrMagnitude < 4f) return; // do not fight the real mouse
            lastScreen = pos;
            if (Mouse.current != null) Mouse.current.WarpCursorPosition(pos);
        }

        private void ShowDot(Vector3 p)
        {
            if (dot == null && !CreateDot()) return;
            dot.layer = panel.gameObject.layer;
            dot.transform.position = p;
            dot.transform.rotation = panel.rotation;
            dot.transform.localScale = Vector3.one * Mathf.Abs(panel.lossyScale.x) * 0.009f;
            if (!dot.activeSelf) dot.SetActive(true);
            dotVisible = true;
        }

        private void HideDot()
        {
            smoothValid = false;
            dotVisible = false;
            if (dot != null && dot.activeSelf) dot.SetActive(false);
        }

        private bool CreateDot()
        {
            Shader shader = Shader.Find("UI/Default");
            if (shader == null) return false;
            const int n = 64;
            Texture2D tex = new Texture2D(n, n, TextureFormat.RGBA32, false);
            Color32[] px = new Color32[n * n];
            for (int y = 0; y < n; y++)
                for (int x = 0; x < n; x++)
                {
                    // White center, dark edge: visible on any background.
                    float r = new Vector2(x - 31.5f, y - 31.5f).magnitude / 31.5f;
                    byte c = (byte)(255 * Mathf.Clamp01((0.68f - r) * 12f));
                    px[y * n + x] = new Color32(c, c, c, (byte)(255 * Mathf.Clamp01((1f - r) * 12f)));
                }
            tex.SetPixels32(px);
            tex.Apply();
            Material m = new Material(shader);
            m.mainTexture = tex;
            m.SetInt("unity_GUIZTestMode", 8); // always visible
            m.renderQueue = 5000;
            dot = new GameObject("PlanetCrafterVR Dot");
            UnityEngine.Object.DontDestroyOnLoad(dot);
            dot.AddComponent<MeshFilter>().sharedMesh = QuadMesh.Get();
            MeshRenderer r2 = dot.AddComponent<MeshRenderer>();
            r2.sharedMaterial = m;
            r2.sortingOrder = 100; // above the menu panel
            return true;
        }

        private void UpdateBackdrop(bool show)
        {
            if (!show) { if (backdrop != null && backdrop.activeSelf) backdrop.SetActive(false); return; }
            if (backdrop == null)
            {
                Shader shader = Shader.Find("Sprites/Default");
                if (shader == null) return;
                backdropMaterial = new Material(shader);
                backdrop = new GameObject("PlanetCrafterVR Menu Background");
                backdrop.AddComponent<MeshFilter>().sharedMesh = QuadMesh.Get();
                MeshRenderer r = backdrop.AddComponent<MeshRenderer>();
                r.sharedMaterial = backdropMaterial;
                r.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;
                r.receiveShadows = false;
            }
            if (backdrop.transform.parent != panel) backdrop.transform.SetParent(panel, false);
            float size = 1f + Settings.MenuBackdropMargin.Value;
            backdrop.transform.localPosition = Vector3.zero;
            backdrop.transform.localRotation = Quaternion.identity;
            backdrop.transform.localScale = new Vector3(size, size, 1f);
            backdrop.layer = panel.gameObject.layer;
            backdropMaterial.color = new Color(0f, 0f, 0f, Settings.MenuBackdropOpacity.Value);
            Renderer pr = panel.GetComponent<Renderer>();
            int queue = pr != null && pr.sharedMaterial != null ? pr.sharedMaterial.renderQueue : 5000;
            backdropMaterial.renderQueue = queue - 1; // drawn just before the menu
            if (!backdrop.activeSelf) backdrop.SetActive(true);
        }

        // UUVR draws the mouse arrow. Make it transparent while the dot is shown.
        private static bool CursorPrefix()
        {
            if (!dotVisible) return true;
            if (blankCursor == null)
            {
                blankCursor = new Texture2D(32, 32, TextureFormat.RGBA32, false);
                blankCursor.SetPixels32(new Color32[32 * 32]);
                blankCursor.Apply();
            }
            Cursor.SetCursor(blankCursor, Vector2.zero, CursorMode.ForceSoftware);
            return false;
        }

        // Is the F5 settings window (BepInExConfigManager) open?
        private bool ConfigManagerOpen()
        {
            if (!configManagerSearched)
            {
                configManagerSearched = true;
                if (Chainloader.PluginInfos.ContainsKey(ConfigManagerGuid))
                {
                    Type ui = AccessTools.TypeByName("ConfigManager.UI.UIManager");
                    PropertyInfo p = ui != null ? AccessTools.Property(ui, "ShowMenu") : null;
                    MethodInfo get = p != null ? p.GetGetMethod(true) : null;
                    if (get != null && get.IsStatic) configManagerOpen = p;
                }
            }
            if (configManagerOpen == null) return false;
            try { return (bool)configManagerOpen.GetValue(null, null); }
            catch { return false; }
        }
    }
}
