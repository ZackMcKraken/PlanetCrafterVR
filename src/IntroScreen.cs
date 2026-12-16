// SPDX-License-Identifier: GPL-3.0-or-later
// Plays the intro video on a cinema screen. The game draws it with its own full screen camera, which
// ends up a few centimeters from your eyes in VR. The video is drawn here on a panel inside a black
// room instead.
using System.Reflection;
using HarmonyLib;
using UnityEngine;
using UnityEngine.Video;

namespace PlanetCrafterVR
{
    internal class IntroScreen
    {
        private const float NeededFar = 30f;
        private const int ZTestAlways = 8;

        private static Component intro;
        private static FieldInfo playerField, textureField, backgroundField, cameraField;

        private GameObject root;
        private Transform screen;
        private Material videoMaterial;
        private Camera vrCam;
        private float vrCamFar;

        internal static void Install()
        {
            System.Type t = AccessTools.TypeByName("SpaceCraft.IntroVideoPlayer");
            if (t != null)
            {
                playerField = AccessTools.Field(t, "_player");
                textureField = AccessTools.Field(t, "_videoTexture");
                backgroundField = AccessTools.Field(t, "_background");
                cameraField = AccessTools.Field(t, "_renderCamera");
            }
            Plugin.Patch(t, "Start", typeof(IntroScreen), null, "StartPostfix");
        }

        private static void StartPostfix(Component __instance) { intro = __instance; }

        internal void Update()
        {
            if (root == null && intro == null) return;
            VideoPlayer player = intro != null && playerField != null ? playerField.GetValue(intro) as VideoPlayer : null;
            bool show = Settings.IntroScreen.Value && player != null && player.isPlaying && player.texture != null;
            if (!show) { if (root != null) Hide(); return; }
            if (root == null) Show(player);
            if (root == null) return;

            // The game shortens the view distance to 1 m during the video and restores it afterwards.
            Camera game = Camera.main;
            if (game != null)
            {
                root.transform.position = vrCam != null ? vrCam.transform.position : game.transform.position;
                if (game.farClipPlane < NeededFar) game.farClipPlane = NeededFar;
            }
            if (vrCam != null && vrCam.farClipPlane < NeededFar) vrCam.farClipPlane = NeededFar;
            videoMaterial.mainTexture = player.texture;
            float w = Settings.IntroWidth.Value;
            float h = w * player.texture.height / Mathf.Max(1f, player.texture.width);
            screen.localPosition = new Vector3(0f, 0f, Settings.IntroDistance.Value);
            screen.localScale = new Vector3(w, h, 1f);
        }

        private void Show(VideoPlayer player)
        {
            try
            {
                Camera game = Camera.main;
                Shader shader = Shader.Find("UI/Default");
                if (shader == null) { intro = null; return; }
                if (game == null) return;
                vrCam = null;
                foreach (Camera c in game.GetComponentsInChildren<Camera>(true))
                    if (c.name == "VrChildCamera") vrCam = c;
                Transform view = vrCam != null ? vrCam.transform : game.transform;
                if (vrCam != null) vrCamFar = vrCam.farClipPlane;

                HideOriginal(player, game);

                root = new GameObject("PlanetCrafterVR Intro");
                root.transform.position = view.position;
                root.transform.rotation = Quaternion.Euler(0f, Mathf.Atan2(view.forward.x, view.forward.z) * Mathf.Rad2Deg, 0f);
                // Six black walls drawn over the world, then the video.
                Material black = MakeMaterial(shader, Color.black, 4000);
                Quaternion[] walls = { Quaternion.identity, Quaternion.Euler(0, 90, 0), Quaternion.Euler(0, 180, 0),
                    Quaternion.Euler(0, 270, 0), Quaternion.Euler(90, 0, 0), Quaternion.Euler(-90, 0, 0) };
                foreach (Quaternion q in walls)
                {
                    Transform wall = MakeQuad("Wall", black);
                    wall.localRotation = q;
                    wall.localPosition = q * new Vector3(0f, 0f, 10f);
                    wall.localScale = new Vector3(20.2f, 20.2f, 1f);
                }
                videoMaterial = MakeMaterial(shader, Color.white, 4001);
                screen = MakeQuad("Video", videoMaterial);
            }
            catch (System.Exception e)
            {
                Plugin.Log.LogWarning("Intro video screen failed: " + e.Message);
                Hide();
            }
        }

        private static void HideOriginal(VideoPlayer player, Camera game)
        {
            if (player.renderMode == VideoRenderMode.CameraNearPlane || player.renderMode == VideoRenderMode.CameraFarPlane)
                player.renderMode = VideoRenderMode.APIOnly;
            GameObject image = textureField != null ? textureField.GetValue(intro) as GameObject : null;
            if (image != null) HideImages(image);
            Component background = backgroundField != null ? backgroundField.GetValue(intro) as Component : null;
            if (background != null) HideImages(background.gameObject);
            Camera own = cameraField != null ? cameraField.GetValue(intro) as Camera : null;
            if (own == null || own == game) return;
            if (player.transform.IsChildOf(own.transform) || intro.transform.IsChildOf(own.transform))
            {
                foreach (Camera c in own.GetComponentsInChildren<Camera>(true)) c.enabled = false;
            }
            else own.gameObject.SetActive(false);
        }

        private static void HideImages(GameObject go)
        {
            Renderer r = go.GetComponent<Renderer>();
            if (r != null) r.enabled = false;
            foreach (Behaviour b in go.GetComponents<Behaviour>())
            {
                string n = b != null ? b.GetType().Name : "";
                if (n == "RawImage" || n == "Image") b.enabled = false;
            }
        }

        private static Material MakeMaterial(Shader s, Color c, int queue)
        {
            Material m = new Material(s);
            m.color = c;
            m.renderQueue = queue;
            m.SetInt("unity_GUIZTestMode", ZTestAlways);
            return m;
        }

        private Transform MakeQuad(string name, Material m)
        {
            GameObject go = new GameObject(name);
            go.transform.SetParent(root.transform, false);
            go.AddComponent<MeshFilter>().sharedMesh = QuadMesh.Get();
            go.AddComponent<MeshRenderer>().sharedMaterial = m;
            return go.transform;
        }

        private void Hide()
        {
            if (root != null) Object.Destroy(root);
            root = null;
            if (vrCam != null)
            {
                if (vrCamFar > 1.01f) vrCam.farClipPlane = vrCamFar;
                else if (Camera.main != null) vrCam.farClipPlane = Camera.main.farClipPlane;
            }
            vrCam = null;
            intro = null;
        }
    }

    // One square, visible from both sides, shared by the intro screen and the menus.
    internal static class QuadMesh
    {
        private static Mesh mesh;
        internal static Mesh Get()
        {
            if (mesh != null) return mesh;
            mesh = new Mesh();
            mesh.hideFlags = HideFlags.HideAndDontSave;
            mesh.vertices = new Vector3[] { new Vector3(-0.5f, -0.5f, 0f), new Vector3(0.5f, -0.5f, 0f), new Vector3(-0.5f, 0.5f, 0f), new Vector3(0.5f, 0.5f, 0f) };
            mesh.uv = new Vector2[] { new Vector2(0, 0), new Vector2(1, 0), new Vector2(0, 1), new Vector2(1, 1) };
            mesh.colors = new Color[] { Color.white, Color.white, Color.white, Color.white };
            mesh.triangles = new int[] { 0, 2, 1, 2, 3, 1 };
            mesh.RecalculateBounds();
            return mesh;
        }
    }
}
