// SPDX-License-Identifier: GPL-3.0-or-later
// Removes depth of field and motion blur, and the post-processing volume that blurs and darkens
// the view while a menu is open.
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.Rendering;
using UnityEngine.Rendering.Universal;
using UnityEngine.SceneManagement;

namespace PlanetCrafterVR
{
    internal class MenuBlur
    {
        private const string MenuVolume = "Global Menus Volume";
        private readonly List<float> pending = new List<float>();
        private float nextScan;

        // Searching the scene is slow, so it is only done after loading a scene and then rarely.
        internal MenuBlur() { SceneManager.sceneLoaded += OnSceneLoaded; }

        private void OnSceneLoaded(Scene s, LoadSceneMode m)
        {
            float t = Time.unscaledTime;
            pending.Add(t + 1f);
            pending.Add(t + 5f);
            pending.Add(t + 15f);
        }

        internal void Update()
        {
            if (!Settings.DisableMenuBlur.Value) return;
            bool due = Time.unscaledTime >= nextScan;
            for (int i = pending.Count - 1; i >= 0; i--)
                if (Time.unscaledTime >= pending[i]) { pending.RemoveAt(i); due = true; }
            if (!due) return;
            nextScan = Time.unscaledTime + 30f;
            foreach (Volume v in Resources.FindObjectsOfTypeAll<Volume>())
            {
                if (v == null) continue;
                VolumeProfile p = v.HasInstantiatedProfile() ? v.profile : v.sharedProfile;
                if (p == null) continue;
                bool all = v.gameObject.name == MenuVolume;
                foreach (VolumeComponent c in p.components)
                    if (c != null && c.active && (all || c is DepthOfField || c is MotionBlur)) c.active = false;
            }
        }
    }
}
