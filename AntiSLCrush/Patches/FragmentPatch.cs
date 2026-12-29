using HarmonyLib;
using LiteNetLib;

namespace AntiSLCrush.Patches
{
    // LiteNetLib keeps incomplete fragmented messages until the peer disconnects and allocates space for all
    // fragments at once, so a few KB of packets can hold hundreds of MB. Limit both numbers.
    [HarmonyPatch(typeof(LiteNetPeer), nameof(LiteNetPeer.AddReliablePacket))]
    internal static class FragmentPatch
    {
        // About 1 MB per message. Clients never send that much.
        private const int MaxFragments = 1024;
        private const int MaxIncompleteMessages = 32;

        private static bool Prefix(LiteNetPeer __instance, NetPacket p)
        {
            if (!p.IsFragmented || __instance._holdedFragments.ContainsKey(p.FragmentId))
                return true;

            if (p.FragmentsTotal <= MaxFragments && __instance._holdedFragments.Count < MaxIncompleteMessages)
                return true;

            OnMessageReceivedPatch.Ban(__instance.Address);

            // Not Main.Log: this is the socket thread, and Time.time only works on the main thread.
            Logger.Error($"[Fragments] Rejected message from IP={__instance.Address}: fragments={p.FragmentsTotal}, incomplete messages={__instance._holdedFragments.Count}.");

            __instance.NetManager.PoolRecycle(p);

            // Releases the memory of the incomplete messages, even if bans are disabled in the config.
            __instance.NetManager.DisconnectPeerForce(__instance);
            return false;
        }
    }
}
