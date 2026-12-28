// Copyright (c) 2026 ui_2506.
// Licensed under the ui_2506 Non-Commercial License.
// See LICENSE.md in the repository root for full license terms.

using HarmonyLib;
using Mirror;
using NorthwoodLib.Pools;
using System.Collections.Generic;

namespace AntiSLCrush.Patches
{
    // The game throws on destroyed objects and the player never finishes joining. Only remove them and leave
    // the rest to the game. Inactive objects must stay: the game skips them itself and can activate them later.
    [HarmonyPatch(typeof(NetworkServer), nameof(NetworkServer.SpawnObserversForConnection))]
    internal static class SpawnObserversForConnectionPatch
    {
        private static bool Prefix(NetworkConnectionToClient conn)
        {
            if (conn == null)
                return false;

            if (!conn.isReady)
                return true;

            List<uint> forRemove = null;

            foreach (KeyValuePair<uint, NetworkIdentity> item in NetworkServer.spawned)
            {
                if (item.Value == null)
                {
                    forRemove ??= ListPool<uint>.Shared.Rent();
                    forRemove.Add(item.Key);
                }
            }

            if (forRemove != null)
            {
                foreach (uint item in forRemove)
                    NetworkServer.spawned.Remove(item);

                Main.Log($"[SpawnObserversForConnection] Removed {forRemove.Count} destroyed network identities.");

                ListPool<uint>.Shared.Return(forRemove);
            }

            return true;
        }
    }
}
