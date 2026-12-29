using HarmonyLib;
using LiteNetLib;

namespace AntiSLCrush.Patches
{
    // Rejected peers are created without channels, so channeled packets cause an NRE.
    [HarmonyPatch(typeof(NetPeer), "ProcessChanneled")]
    internal static class NetPeerProcessChanneledPatch
    {
        // Four underscores: Harmony's "___" prefix + the "_channels" field.
        private static bool Prefix(NetPeer __instance, NetPacket packet, BaseChannel[] ____channels)
        {
            if (packet == null || __instance.NetManager == null)
                return false;

            if (____channels != null)
                return true;

            __instance.NetManager.PoolRecycle(packet);
            return false;
        }
    }
}
