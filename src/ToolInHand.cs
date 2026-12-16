// SPDX-License-Identifier: GPL-3.0-or-later
// Shows the multi-tool in the player's hand.
// The tool normally hangs from animated arms below the camera. UUVR rotates the camera with the head
// while rendering, which would drag the tool along, so the tool is moved below the player object and
// placed in world space, exactly like the laser. The rest of the hierarchy must not change: the game
// looks objects up by path while loading the player.
using UnityEngine;

namespace PlanetCrafterVR
{
    internal class ToolInHand
    {
        private const float ReadyDelay = 3f; // time for the game to finish setting up the player

        private readonly System.Type screenType = HarmonyLib.AccessTools.TypeByName("SpaceCraft.MultiToolScreen");
        private Transform body, tool, originalParent;
        private Vector3 originalPos;
        private Quaternion originalRot;
        private Quaternion toolToCamera = Quaternion.identity;
        private SkinnedMeshRenderer[] arms = new SkinnedMeshRenderer[0];
        private bool detached, armsHidden;
        private float nextSearch, foundAt;

        internal void LateUpdate(Camera cam)
        {
            if (!Settings.ToolInHand.Value)
            {
                SetArmsHidden(false);
                Reattach();
                return;
            }
            if (tool == null || body == null || body.parent != cam.transform) { Reattach(); Find(cam); }
            Place(cam);
            SetArmsHidden(tool != null && Settings.HideArms.Value);
        }

        private void Find(Camera cam)
        {
            if (screenType == null || Time.unscaledTime < nextSearch) return;
            nextSearch = Time.unscaledTime + 2f;
            tool = null;
            body = null;
            Component screen = cam.GetComponentInChildren(screenType, true);
            if (screen == null) return;

            Transform t = screen.transform;
            while (t.parent != null && t.parent != cam.transform) t = t.parent;
            if (t.parent != cam.transform) return;
            body = t;

            // The tool root is the highest parent with "tool" in its name.
            tool = screen.transform.parent != null ? screen.transform.parent : screen.transform;
            for (Transform p = screen.transform; p != null && p != body; p = p.parent)
                if (p.name.ToLowerInvariant().Contains("tool")) tool = p;
            arms = body.GetComponentsInChildren<SkinnedMeshRenderer>(true);
            // The game points the tool straight ahead of the camera. Keep that orientation in the hand.
            toolToCamera = Quaternion.Inverse(cam.transform.rotation) * tool.rotation;
            foundAt = Time.unscaledTime;
        }

        private void Place(Camera cam)
        {
            if (body == null || tool == null || Time.unscaledTime - foundAt < ReadyDelay) return;
            if (HandAim.HandFrame < Time.frameCount - 2) return;
            if (!detached)
            {
                Transform holder = cam.transform.parent;
                if (holder == null) return;
                originalParent = tool.parent;
                originalPos = tool.localPosition;
                originalRot = tool.localRotation;
                tool.SetParent(holder, true);
                detached = true;
            }
            Quaternion hand = HandAim.HandRot;
            tool.rotation = hand * Quaternion.Euler(Settings.ToolRotation.Value) * toolToCamera;
            tool.position = HandAim.HandPos + hand * Settings.ToolOffset.Value;
        }

        private void Reattach()
        {
            if (!detached) return;
            detached = false;
            if (tool == null || originalParent == null) return;
            tool.SetParent(originalParent, false);
            tool.localPosition = originalPos;
            tool.localRotation = originalRot;
        }

        private void SetArmsHidden(bool hide)
        {
            if (!hide && !armsHidden) return;
            for (int i = 0; i < arms.Length; i++)
                if (arms[i] != null && arms[i].enabled == hide) arms[i].enabled = !hide;
            armsHidden = hide;
        }
    }
}
