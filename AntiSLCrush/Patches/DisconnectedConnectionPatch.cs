using HarmonyLib;
using Mirror;
using System.Runtime.CompilerServices;

namespace AntiSLCrush.Patches
{
    // When a message can't be read, Mirror disconnects the sender but keeps handling the rest of the batch,
    // so one packet can cause hundreds of exceptions. Remember disconnected connections and ignore their data.
    [HarmonyPatch(typeof(NetworkConnectionToClient), nameof(NetworkConnectionToClient.Disconnect))]
    internal static class DisconnectedConnectionPatch
    {
        // Every new connection is a new object, so nothing has to be cleared. IDs can be reused.
        private static readonly ConditionalWeakTable<NetworkConnectionToClient, object> Disconnected = new();

        internal static bool IsDisconnected(NetworkConnectionToClient connection) =>
            Disconnected.TryGetValue(connection, out _);

        private static void Postfix(NetworkConnectionToClient __instance) =>
            Disconnected.GetValue(__instance, _ => new object());
    }
}
