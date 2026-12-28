// Copyright (c) 2026 ui_2506.
// Licensed under the ui_2506 Non-Commercial License.
// See LICENSE.md in the repository root for full license terms.

using HarmonyLib;
using LiteNetLib;
using System;
using System.Collections.Concurrent;
using System.Collections.Generic;
using System.Diagnostics;
using System.Net;

namespace AntiSLCrush.Patches
{
    [HarmonyPatch(typeof(LiteNetManager), "OnMessageReceived")]
    internal static class OnMessageReceivedPatch
    {
        // LiteNetLib checks all remembered status requests for every new one.
        private const int MaxStatusRequests = 256;

        // For data that a real client never sends.
        internal const double AttackBanSeconds = 180;

        // For cases that can also happen to normal players.
        internal const double ShortBanSeconds = 10;

        private static readonly ConcurrentDictionary<IPAddress, double> BannedIps = new();
        private static readonly Stopwatch Clock = Stopwatch.StartNew();

        internal static void Ban(string ip, double seconds = AttackBanSeconds)
        {
            if (IPAddress.TryParse(ip, out IPAddress address))
                Ban(address, seconds);
        }

        internal static void Ban(IPAddress address, double seconds = AttackBanSeconds)
        {
            double until = Clock.Elapsed.TotalSeconds + seconds;

            // A short ban must not replace a longer one.
            BannedIps.AddOrUpdate(address, until, (_, old) => Math.Max(old, until));
        }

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

            // Only the socket thread uses this dictionary.
            if (__instance._challenges.Count >= MaxStatusRequests)
                __instance._challenges.Clear();

            return true;
        }

        // Players reconnect after a round restart, so only bans for attacks are kept.
        internal static void ClearShortBans()
        {
            double limit = Clock.Elapsed.TotalSeconds + ShortBanSeconds;

            foreach (KeyValuePair<IPAddress, double> ban in BannedIps)
            {
                if (ban.Value <= limit)
                    BannedIps.TryRemove(ban.Key, out _);
            }
        }

        internal static void Clear() => BannedIps.Clear();
    }
}
