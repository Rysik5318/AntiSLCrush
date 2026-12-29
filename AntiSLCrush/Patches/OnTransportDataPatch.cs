// Copyright (c) 2026 ui_2506.
// Licensed under the ui_2506 Non-Commercial License.
// See LICENSE.md in the repository root for full license terms.

using HarmonyLib;
using LiteNetLib;
using Mirror;
using Mirror.LiteNetLib4Mirror;
using System.Collections.Generic;

namespace AntiSLCrush.Patches
{
    [HarmonyPatch(typeof(NetworkServer), nameof(NetworkServer.OnTransportData))]
    internal static class OnTransportDataPatch
    {
        private static readonly List<int> _kickedList = [];

        private static bool Prefix(int connectionId)
        {
            if (connectionId == 0)
                return true;

            // Data can still arrive until the transport drops a disconnected connection.
            if (NetworkServer.connections.TryGetValue(connectionId, out NetworkConnectionToClient connection))
                return !DisconnectedConnectionPatch.IsDisconnected(connection);

            if (!_kickedList.Contains(connectionId))
            {
                _kickedList.Add(connectionId);

                // The peer has already left, this is the rest of its data. ServerGetClientAddress would throw.
                if (!LiteNetLib4MirrorServer.Peers.TryGetValue(connectionId, out NetPeer peer))
                    return false;

                Main.Log($"[OnTransportDataPath] Unknown connectionId:{connectionId}, disconnecting.");

                OnMessageReceivedPatch.Ban(peer.Address, OnMessageReceivedPatch.ShortBanSeconds);

                Transport.active?.ServerDisconnect(connectionId);
            }

            return false;
        }

        // A batch is always handled completely. If something is left, a message length was wrong:
        // Mirror only logs it, keeps the batch in memory and the client connected.
        private static void Postfix(int connectionId)
        {
            if (connectionId == 0 || NetworkServer.isLoadingScene)
                return;

            if (!NetworkServer.connections.TryGetValue(connectionId, out NetworkConnectionToClient connection)
                || DisconnectedConnectionPatch.IsDisconnected(connection)
                || connection.unbatcher.BatchesCount == 0)
                return;

            NetworkServerUnpackPatch.Reject(connection, "Batch");
            connection.Disconnect();
        }

        internal static void Clear()
        {
            _kickedList.Clear();

            OnMessageReceivedPatch.ClearShortBans();
        }
    }
}
