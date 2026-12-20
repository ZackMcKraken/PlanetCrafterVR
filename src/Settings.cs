// SPDX-License-Identifier: GPL-3.0-or-later
// All settings, editable in game with F5 when BepInExConfigManager is installed.
using BepInEx.Configuration;
using UnityEngine;

namespace PlanetCrafterVR
{
    internal static class Settings
    {
        internal static ConfigEntry<bool> SetUpUuvr;
        internal static ConfigEntry<bool> AimWithHand, LeftHanded, LockPitch, HideCrosshair;
        internal static ConfigEntry<float> RayPitch, MainMenuYaw;
        internal static ConfigEntry<bool> HeadMovement;
        internal static ConfigEntry<int> HeadRange;
        internal static ConfigEntry<bool> ShowLaser;
        internal static ConfigEntry<float> LaserLength;
        internal static ConfigEntry<bool> ToolInHand, HideArms, HideMinedRocks;
        internal static ConfigEntry<Vector3> ToolOffset, ToolRotation, LaserRotation, LaserOffset;
        internal static ConfigEntry<bool> UseButtons, UseSticks, RunToggle, SnapTurn, GripBuildMultiple;
        internal static ConfigEntry<float> SmoothTurnSpeed, SnapTurnSize, BuildRotationStep;
        internal static ConfigEntry<bool> MenuPointer, MenuDot, MenuBackdrop, SettingsWindowFixes, DisableMenuBlur, RemoveFrameCap;
        // Whole numbers from 0 or 1 to 10: decimals are awkward to type, and a comma typed as the decimal
        // separator (French and many other languages) is not accepted.
        internal static ConfigEntry<int> MenuSmoothing, MenuBackdropOpacity, MenuBackdropMargin;
        internal static ConfigEntry<bool> IntroScreen;
        internal static ConfigEntry<float> IntroDistance, IntroWidth;

        internal static void Bind(ConfigFile c)
        {
            SetUpUuvr = c.Bind("General", "Set up UUVR on next launch", true,
                "Applies the UUVR settings this mod was tested with, once. Turns itself off afterwards.");

            AimWithHand = c.Bind("Aiming", "Aim with controller", true,
                "The game aims from your controller instead of the center of the screen.");
            LeftHanded = c.Bind("Aiming", "Left handed (untested)", false,
                "Aim with the left controller and swap the triggers. Restart the game after changing this.");
            RayPitch = c.Bind("Aiming", "Ray pitch (degrees)", 30f,
                "Tilts the aiming ray down relative to the controller, for a natural wrist position.");
            LockPitch = c.Bind("Aiming", "Lock vertical mouse look", true,
                "Mouse and stick only turn left and right. Look up and down with your head.");
            HideCrosshair = c.Bind("Aiming", "Hide crosshair", true,
                "Hides the crosshair in the center of the view, not needed with the laser.");

            HeadMovement = c.Bind("Head", "Head movement", true,
                "Leaning and crouching move your view in the game. Off: the world follows your head.");
            HeadRange = c.Bind("Head", "Head movement range (cm)", 50, new ConfigDescription(
                "How far you can lean in any direction before the world follows you.", new AcceptableValueRange<int>(10, 150)));

            ShowLaser = c.Bind("Laser", "Show laser", true, "Shows a line where you aim.");
            LaserLength = c.Bind("Laser", "Laser length (m)", 4f, "Length of the laser.");

            ToolInHand = c.Bind("Tool", "Hold tool in hand", true,
                "Puts the multi-tool in your hand instead of in front of the camera.");
            HideArms = c.Bind("Tool", "Hide arms", true,
                "Hides the character arms, which cannot follow your real hands.");
            HideMinedRocks = c.Bind("Tool", "Hide mined chunks", true,
                "Hides the chunks flying to the tool while mining. They are drawn at the wrong place in VR.");
            ToolOffset = c.Bind("Tool", "Tool position", new Vector3(0f, 0f, -0.05f),
                "Tool position relative to the controller, in meters (x right, y up, z forward).");
            ToolRotation = c.Bind("Tool", "Tool rotation", new Vector3(1f, 10f, 0f),
                "Tool rotation relative to the controller, in degrees (x pitch, y yaw, z roll).");
            LaserRotation = c.Bind("Tool", "Laser rotation", new Vector3(12f, 10f, 0f),
                "Rotates only the laser, to line it up with the barrel (positive x down, positive y right).");
            LaserOffset = c.Bind("Tool", "Laser position (cm)", new Vector3(-3f, 6f, 1f),
                "Moves only the start of the laser, in centimeters (x right, y up, z forward).");

            UseButtons = c.Bind("Controls", "Use controller buttons", true, "Turns all controller input on or off.");
            UseSticks = c.Bind("Controls", "Use sticks", true, "Left stick moves, right stick turns and scrolls.");
            RunToggle = c.Bind("Controls", "Toggle run", true,
                "On: click the left stick to start or stop running. Off: run while the stick is held down.");
            GripBuildMultiple = c.Bind("Controls", "Grip builds several times", true,
                "Holding the right grip holds Ctrl, the game's key to place the same object again or move all items of a kind.");
            SnapTurn = c.Bind("Controls", "Snap turn", false, "Turn in steps, more comfortable if you get motion sick.");
            SmoothTurnSpeed = c.Bind("Controls", "Smooth turn speed", 2500f, "Higher turns faster.");
            SnapTurnSize = c.Bind("Controls", "Snap turn size", 300f, "Higher turns more per step.");
            BuildRotationStep = c.Bind("Controls", "Build rotation step (degrees)", 45f,
                "Angle of each right stick step when rotating an object to build.");

            MenuPointer = c.Bind("Menus", "Point at menus", true, "The mouse cursor follows your controller in menus.");
            MenuDot = c.Bind("Menus", "Show dot", true, "Shows a dot where you point instead of the delayed mouse arrow.");
            MenuSmoothing = c.Bind("Menus", "Pointer smoothing (0 to 10)", 5, new ConfigDescription(
                "Reduces hand shake. 0 is direct, 10 is very steady.", new AcceptableValueRange<int>(0, 10)));
            MenuBackdrop = c.Bind("Menus", "Dark background", true, "Adds a dark background behind menus, for readability.");
            MenuBackdropOpacity = c.Bind("Menus", "Background opacity (1 to 10)", 8, new ConfigDescription(
                "1 is almost invisible, 10 is black.", new AcceptableValueRange<int>(1, 10)));
            MenuBackdropMargin = c.Bind("Menus", "Background margin (0 to 10)", 0, new ConfigDescription(
                "Makes the background larger than the menu, by 10 percent per step. 0 is the size of the menu.",
                new AcceptableValueRange<int>(0, 10)));
            SettingsWindowFixes = c.Bind("Menus", "Improve settings window", true,
                "The F5 window opens without clicking in the game first, fills the screen and pauses the game controls.");
            DisableMenuBlur = c.Bind("Menus", "Disable blur", true,
                "Removes the depth of field and motion blur that make the headset image blurry. Restart after changing this.");
            RemoveFrameCap = c.Bind("Menus", "Remove frame rate limit", true,
                "The game limits the main menu to 60 frames per second. In VR the headset sets the pace.");
            MainMenuYaw = c.Bind("Menus", "Main menu rotation (degrees)", 200f,
                "Turns the main menu so that the planet is behind it. 0 disables it.");

            IntroScreen = c.Bind("Intro video", "Cinema screen", true, "Plays the intro video on a screen at a distance.");
            IntroDistance = c.Bind("Intro video", "Distance (m)", 4f, "Distance to the screen.");
            IntroWidth = c.Bind("Intro video", "Width (m)", 4.5f, "Width of the screen.");
        }
    }
}
