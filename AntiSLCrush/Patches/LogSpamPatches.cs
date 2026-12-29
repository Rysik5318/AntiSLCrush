using HarmonyLib;
using LiteNetLib;
using Mirror;
using Mirror.RemoteCalls;

namespace AntiSLCrush.Patches
{
    // The game only logs these cases and keeps the client connected, so they can be used to flood the log.
    [HarmonyPatch(typeof(NetworkServer), nameof(NetworkServer.OnCommandMessage))]
    internal static class InvalidCommandLogPatch
    {
        private static readonly LogLimiter Limiter = new();

        private static bool Prefix(NetworkConnectionToClient conn, CommandMessage msg) =>
            !conn.isReady
            || !NetworkServer.spawned.TryGetValue(msg.netId, out NetworkIdentity identity)
            || IsValid(conn, msg, identity)
            || Limiter.Allow();

        // The same checks as in OnCommandMessage and HandleRemoteCall.
        private static bool IsValid(NetworkConnectionToClient conn, CommandMessage msg, NetworkIdentity identity)
        {
            if (identity == null || msg.componentIndex >= identity.NetworkBehaviours.Length)
                return false;

            return RemoteProcedureCalls.GetInvokerForHash(msg.functionHash, RemoteCallType.Command, out Invoker invoker)
                && (!invoker.cmdRequiresAuthority || identity.connectionToClient == conn)
                && invoker.componentType.IsInstanceOfType(identity.NetworkBehaviours[msg.componentIndex]);
        }
    }

    [HarmonyPatch(typeof(NetworkManager), nameof(NetworkManager.OnServerAddPlayerInternal))]
    internal static class AddPlayerLogPatch
    {
        private static readonly LogLimiter Limiter = new();

        private static bool Prefix(NetworkConnectionToClient conn) =>
            conn.identity == null || Limiter.Allow();
    }

    // Any address can cause "DataReceived: bad!", even without a connection. Runs on the socket thread.
    [HarmonyPatch(typeof(NetDebug), nameof(NetDebug.WriteError))]
    internal static class NetDebugLogPatch
    {
        private static readonly LogLimiter Limiter = new();

        private static bool Prefix() => Limiter.Allow();
    }
}
