using HarmonyLib;
using InventorySystem.Searching;
using Mirror;
using System;

namespace AntiSLCrush.Patches
{
    // A pickup request contains the time of the client. The game compares it with its own time, but NaN passes every
    // comparison and the item is picked up at once. Broken time is replaced, so the pickup takes as long as usual.
    // Nobody is banned or disconnected for it.
    [HarmonyPatch(typeof(SearchSessionPipe), nameof(SearchSessionPipe.HandleRequest))]
    internal static class SearchRequestPatch
    {
        // Far more than the ping and the longest search.
        private const double MaxDifference = 60;
        private const double MaxDuration = 3600;

        private static void Prefix(ref SearchRequest request) => Fix(ref request, NetworkTime.time);

        internal static void Fix(ref SearchRequest request, double now)
        {
            double duration = request.FinishTime - request.InitialTime;

            // Written so that NaN is not valid.
            bool valid = Math.Abs(request.InitialTime - now) <= MaxDifference && duration >= 0 && duration <= MaxDuration;

            if (valid)
                return;

            // The game adds the real search time of the item to it.
            request.InitialTime = now;
            request.FinishTime = now;
        }
    }
}
