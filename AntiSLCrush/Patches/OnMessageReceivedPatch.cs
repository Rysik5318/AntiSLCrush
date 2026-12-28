// Copyright (c) 2026 ui_2506.
// Licensed under the ui_2506 Non-Commercial License.
// See LICENSE.md in the repository root for full license terms.

using HarmonyLib;
using LiteNetLib;
using System.Collections.Concurrent;
using System.Diagnostics;
using System.Net;

namespace AntiSLCrush.Patches
{
    [HarmonyPatch(typeof(LiteNetManager), "OnMessageReceived")]
    internal static class OnMessageReceivedPatch
    {
        private const double BanSeconds = 10;

        private static readonly ConcurrentDictionary<IPAddress, double> BannedIps = new();
        private static readonly Stopwatch Clock = Stopwatch.StartNew();

        internal static void Ban(string ip)
        {
            if (IPAddress.TryParse(ip, out IPAddress address))
                Ban(address);
        }

        internal static void Ban(IPAddress address) =>
            BannedIps[address] = Clock.Elapsed.TotalSeconds + BanSeconds;

        private static bool Prefix(LiteNetManager __instance, NetPacket packet, IPEndPoint remoteEndPoint)
        {
            if (packet == null || remoteEndPoint?.Address == null)
                return false;

            IPAddress address = remoteEndPoint.Address;

            if (BannedIps.TryGetValue(address, out double until))
            {
                if (until > Clock.Elapsed.TotalSeconds)
                {
                    __instance.PoolRecycle(packet);
                    return false;
                }

                BannedIps.TryRemove(address, out _);
            }

            return true;
        }

        internal static void Clear() => BannedIps.Clear();
    }
}
