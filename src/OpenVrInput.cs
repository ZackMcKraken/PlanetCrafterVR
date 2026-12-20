// SPDX-License-Identifier: GPL-3.0-or-later
// Buttons in OpenVR mode, read from SteamVR's IVRInput interface. UUVR gives SteamVR an action
// manifest that presents the controllers as a virtual Xbox controller: /actions/Xbox/in/A, RT, ...
using System;
using System.Collections.Generic;
using System.Runtime.InteropServices;
using UnityEngine;

namespace PlanetCrafterVR
{
    internal class OpenVrInput : IVrInput
    {
        [StructLayout(LayoutKind.Sequential)]
        private struct ActiveActionSet
        {
            public ulong ActionSet, RestrictedToDevice, SecondaryActionSet;
            public uint Padding;
            public int Priority;
        }

        [StructLayout(LayoutKind.Sequential)]
        private struct DigitalData
        {
            [MarshalAs(UnmanagedType.I1)] public bool Active;
            public ulong Origin;
            [MarshalAs(UnmanagedType.I1)] public bool State;
            [MarshalAs(UnmanagedType.I1)] public bool Changed;
            public float UpdateTime;
        }

        [StructLayout(LayoutKind.Sequential)]
        private struct AnalogData
        {
            [MarshalAs(UnmanagedType.I1)] public bool Active;
            public ulong Origin;
            public float X, Y, Z, DeltaX, DeltaY, DeltaZ, UpdateTime;
        }

        // Function table of IVRInput_010.
        [UnmanagedFunctionPointer(CallingConvention.StdCall)]
        private delegate int SetManifestFn([MarshalAs(UnmanagedType.LPStr)] string path);
        [UnmanagedFunctionPointer(CallingConvention.StdCall)]
        private delegate int GetHandleFn([MarshalAs(UnmanagedType.LPStr)] string name, ref ulong handle);
        [UnmanagedFunctionPointer(CallingConvention.StdCall)]
        private delegate int UpdateStateFn([In, Out] ActiveActionSet[] sets, uint sizeOfSet, uint setCount);
        [UnmanagedFunctionPointer(CallingConvention.StdCall)]
        private delegate int GetDigitalFn(ulong action, ref DigitalData data, uint size, ulong restrictToDevice);
        [UnmanagedFunctionPointer(CallingConvention.StdCall)]
        private delegate int GetAnalogFn(ulong action, ref AnalogData data, uint size, ulong restrictToDevice);

        [DllImport("openvr_api", EntryPoint = "VR_GetGenericInterface", CallingConvention = CallingConvention.Cdecl)]
        private static extern IntPtr GetGenericInterface([MarshalAs(UnmanagedType.LPStr)] string version, ref int error);

        private readonly Dictionary<string, ulong> handles = new Dictionary<string, ulong>();
        private readonly ActiveActionSet[] sets = new ActiveActionSet[1];
        private GetHandleFn getAction;
        private UpdateStateFn updateState;
        private GetDigitalFn getDigital;
        private GetAnalogFn getAnalog;
        private bool ready, failed;
        private float nextTry;

        public bool Ready { get { return ready; } }

        public void Update()
        {
            if (!ready) TryInit();
            if (ready) updateState(sets, (uint)Marshal.SizeOf(typeof(ActiveActionSet)), 1);
        }

        private static T Fn<T>(IntPtr table, int index) where T : class
        {
            return Marshal.GetDelegateForFunctionPointer(Marshal.ReadIntPtr(table, index * IntPtr.Size), typeof(T)) as T;
        }

        private void TryInit()
        {
            if (failed || Time.unscaledTime < nextTry) return;
            nextTry = Time.unscaledTime + 3f;
            try
            {
                int err = 0;
                IntPtr table = GetGenericInterface("FnTable:IVRInput_010", ref err);
                if (table == IntPtr.Zero) return; // SteamVR not ready yet
                getAction = Fn<GetHandleFn>(table, 2);
                updateState = Fn<UpdateStateFn>(table, 4);
                getDigital = Fn<GetDigitalFn>(table, 5);
                getAnalog = Fn<GetAnalogFn>(table, 6);
                Fn<SetManifestFn>(table, 0)(System.IO.Path.Combine(Application.streamingAssetsPath, "SteamVR/actions.json").Replace('/', '\\'));
                ulong set = 0;
                err = Fn<GetHandleFn>(table, 1)("/actions/Xbox", ref set);
                if (err != 0 || set == 0)
                {
                    failed = true;
                    Plugin.Log.LogWarning("SteamVR action set not found (code " + err + "): buttons unavailable.");
                    return;
                }
                sets[0].ActionSet = set;
                ready = true;
                Plugin.Log.LogInfo("SteamVR controller input ready.");
            }
            catch (Exception e)
            {
                failed = true;
                Plugin.Log.LogWarning("SteamVR controller input unavailable: " + e.Message);
            }
        }

        private ulong Handle(string action)
        {
            ulong h;
            if (handles.TryGetValue(action, out h)) return h;
            getAction("/actions/Xbox/in/" + action, ref h);
            handles[action] = h;
            return h;
        }

        public bool GetButton(string action)
        {
            if (!ready) return false;
            DigitalData d = new DigitalData();
            getDigital(Handle(action), ref d, (uint)Marshal.SizeOf(typeof(DigitalData)), 0);
            return d.Active && d.State;
        }

        public Vector2 GetAxis(string action)
        {
            if (!ready) return Vector2.zero;
            // UUVR's SteamVR actions have no grip, only the bumpers LB and RB, which the player can bind to the
            // grips in SteamVR's controller settings.
            if (action == "GripLeft" || action == "GripRight") return new Vector2(GetButton(action == "GripLeft" ? "LB" : "RB") ? 1f : 0f, 0f);
            AnalogData d = new AnalogData();
            getAnalog(Handle(action), ref d, (uint)Marshal.SizeOf(typeof(AnalogData)), 0);
            return d.Active ? new Vector2(d.X, d.Y) : Vector2.zero;
        }
    }
}
