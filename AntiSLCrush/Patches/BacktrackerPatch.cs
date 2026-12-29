using HarmonyLib;
using PlayerRoles.FirstPersonControl;
using System;
using System.Collections.Generic;
using UnityEngine;

namespace AntiSLCrush.Patches
{
    // Attacks move players to the positions claimed by the client, check for hits and move them back. When the
    // command is cut off, reading it throws in between and the players stay where the client has put them.
    // Every backtracker is only used while one message is handled, so whatever is left after it can be restored.
    [HarmonyPatch(typeof(FpcBacktracker), MethodType.Constructor, typeof(ReferenceHub), typeof(Vector3), typeof(Quaternion), typeof(float), typeof(float), typeof(bool), typeof(bool))]
    internal static class BacktrackerPatch
    {
        // Main thread only.
        private static readonly List<FpcBacktracker> Created = [];

        private static void Postfix(FpcBacktracker __instance)
        {
            if (NetworkServerUnpackPatch.IsReadingClientMessage)
                Created.Add(__instance);
        }

        internal static void RestoreAll()
        {
            if (Created.Count == 0)
                return;

            // In reverse order, because the same player can be moved twice. Does nothing if already restored.
            for (int i = Created.Count - 1; i >= 0; i--)
            {
                try
                {
                    Created[i].RestorePosition();
                }
                catch (Exception e)
                {
                    Main.Log($"[BacktrackerPatch] Failed to restore a position: {e.Message}", true);
                }
            }

            Created.Clear();
        }
    }
}
