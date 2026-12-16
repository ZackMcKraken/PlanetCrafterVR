// SPDX-License-Identifier: GPL-3.0-or-later
// Keeps the game's own input actions from reacting to VR controllers. Otherwise the game switches to
// gamepad mode and moves the mouse cursor to a corner.
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.InputSystem;
using UnityEngine.InputSystem.Utilities;
using UnityEngine.SceneManagement;

namespace PlanetCrafterVR
{
    internal class XrIsolation
    {
        private float nextCheck;
        private int lastDeviceCount = -1;
        private bool sceneChanged = true;
        private InputActionAsset[] assets = new InputActionAsset[0];

        internal XrIsolation()
        {
            SceneManager.sceneLoaded += delegate { sceneChanged = true; nextCheck = 0f; };
        }

        private static bool IsXrDevice(InputDevice d)
        {
            string name = d.description.interfaceName;
            return name != null && (name.StartsWith("XR") || name.Contains("OpenVR"));
        }

        internal void Update()
        {
            if (Time.unscaledTime < nextCheck) return;
            nextCheck = Time.unscaledTime + 5f;
            ReadOnlyArray<InputDevice> all = InputSystem.devices;
            if (!sceneChanged && all.Count == lastDeviceCount) return;
            // Slow, so only at startup and after loading a scene.
            if (sceneChanged) assets = Resources.FindObjectsOfTypeAll<InputActionAsset>();
            sceneChanged = false;
            lastDeviceCount = all.Count;

            List<InputDevice> allowed = new List<InputDevice>();
            for (int i = 0; i < all.Count; i++)
                if (!IsXrDevice(all[i])) allowed.Add(all[i]);
            ReadOnlyArray<InputDevice> devices = new ReadOnlyArray<InputDevice>(allowed.ToArray());
            for (int i = 0; i < assets.Length; i++)
                if (assets[i] != null) assets[i].devices = devices;
        }
    }
}
