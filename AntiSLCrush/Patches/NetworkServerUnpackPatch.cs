// Original: AntiSLCrush by ui_2506 (ui_2506 Non-Commercial License).
// Modified: added length check for EncryptedMessageOutside, ignore data of disconnected connections,
// reject truncated pings, ban senders of data rejected by other patches, limit size, rate and handling time of messages.

using HarmonyLib;
using Mirror;
using System;
using System.Diagnostics;
using System.Runtime.CompilerServices;
using UserSettings.ServerSpecific;

namespace AntiSLCrush.Patches
{
    [HarmonyPatch(typeof(NetworkServer), nameof(NetworkServer.UnpackAndInvoke))]
    internal static class NetworkServerUnpackPatch
    {
        private const int MaxReadyDuplicates = 2;
        private const int ReadyWindowMs = 1000;

        // Only connections that sent a duplicate need a counter. IDs can be reused.
        private static readonly ConditionalWeakTable<NetworkConnectionToClient, ReadyCounter> ReadyCounters = new();

        private sealed class ReadyCounter
        {
            public int WindowStart;
            public int Duplicates;
        }

        // The sender of the message that is being handled right now by this thread.
        // Must be thread-local: signatures of join requests are checked on another thread at the same time,
        // and a rejected one would ban the player whose message the main thread is handling.
        [ThreadStatic]
        private static NetworkConnectionToClient _current;

        // Main thread only.
        private static long _startTime;

        internal static bool IsReadingClientMessage => _current != null;

        private static void Finalizer()
        {
            if (_current == null)
                return;

            BacktrackerPatch.RestoreAll();

            if (_current.connectionId != 0)
                MessageLimiter.AddTime(_current, Stopwatch.GetTimestamp() - _startTime);

            _current = null;
        }

        // For patches that reject data while the message is being read and don't know the sender.
        internal static void BanCurrentSender(string messageName)
        {
            if (_current != null)
                Reject(_current, messageName);
        }

        internal static void Reject(NetworkConnectionToClient connection, string messageName)
        {
            string ip = connection.address;

            OnMessageReceivedPatch.Ban(ip);

            Main.Log($"[{messageName}] Rejected malformed packet from IP={ip}, connectionId={connection.connectionId}.", true);
        }

        private static bool Prefix(NetworkConnectionToClient connection, NetworkReader reader, ref bool __result)
        {
            // Stops the batch: OnTransportData returns on false.
            if (DisconnectedConnectionPatch.IsDisconnected(connection))
            {
                __result = false;
                return false;
            }

            _current = connection;
            _startTime = Stopwatch.GetTimestamp();

            if (reader.Remaining < sizeof(ushort))
                return true;

            int start = reader.Position;

            ushort id = reader.ReadUShort();

            reader.Position = start;

            if (connection.connectionId != 0)
            {
                string reason = MessageLimiter.Check(connection, id, reader.Remaining);

                if (reason != null)
                {
                    // Not banned: a limit is less certain than data that can't be valid.
                    Main.Log($"[MessageLimiter] Disconnecting IP={connection.address}, connectionId={connection.connectionId}: {reason}.", true);

                    __result = false;
                    return false;
                }
            }

            if (id == NetworkMessageId<ReadyMessage>.Id && connection.connectionId != 0)
                return HandleReady(connection, ref __result);

            // The game always sends the time with a ping.
            if (id == NetworkMessageId<NetworkPingMessage>.Id)
            {
                if (reader.Remaining >= sizeof(ushort) + sizeof(double))
                    return true;

                Reject(connection, nameof(NetworkPingMessage));

                __result = false;
                return false;
            }

            // Header size including the array length (last int).
            int headerSize;
            string messageName;

            if (id == NetworkMessageId<SSSClientResponse>.Id)
            {
                headerSize = sizeof(ushort) + sizeof(byte) + sizeof(int) * 2;
                messageName = nameof(SSSClientResponse);
            }
            else if (id == NetworkMessageId<EncryptedChannelManager.EncryptedMessageOutside>.Id)
            {
                headerSize = sizeof(ushort) + sizeof(byte) + sizeof(int);
                messageName = nameof(EncryptedChannelManager.EncryptedMessageOutside);
            }
            else
            {
                return true;
            }

            // Reject before the array is allocated. OnTransportData disconnects on false.
            if (reader.Remaining >= headerSize)
            {
                reader.Position = start + headerSize - sizeof(int);

                int length = reader.ReadInt();

                bool valid = length >= 0 && length <= reader.Remaining;

                reader.Position = start;

                if (valid)
                    return true;
            }

            Reject(connection, messageName);

            __result = false;
            return false;
        }

        private static bool HandleReady(NetworkConnectionToClient connection, ref bool result)
        {
            if (!ReadyCounters.TryGetValue(connection, out ReadyCounter counter))
            {
                if (!connection.isReady)
                    return true;

                counter = new ReadyCounter();
                ReadyCounters.Add(connection, counter);
            }

            // Disconnect clears isReady before all queued data has necessarily gone away.
            if (counter.Duplicates > MaxReadyDuplicates)
            {
                result = false;
                return false;
            }

            if (!connection.isReady)
            {
                // A new scene can legitimately require another ready transition.
                counter.Duplicates = 0;
                return true;
            }

            int now = Environment.TickCount;

            if (counter.Duplicates == 0 || unchecked((uint)(now - counter.WindowStart)) >= ReadyWindowMs)
            {
                counter.WindowStart = now;
                counter.Duplicates = 0;
            }

            // Consume isolated duplicates. On failure Mirror disconnects and stops the batch.
            result = ++counter.Duplicates <= MaxReadyDuplicates;

            if (!result)
            {
                string ip = connection.address;
                OnMessageReceivedPatch.Ban(ip);
                Main.Log($"[ReadyMessage] Spam from IP={ip}, connectionId={connection.connectionId}.", true);
            }

            return false;
        }
    }
}
