using InventorySystem.Items.Autosync;
using Mirror;
using PlayerRoles.FirstPersonControl.NetworkMessages;
using PlayerRoles.Subroutines;
using System;
using System.Collections.Generic;
using System.Diagnostics;
using System.Runtime.CompilerServices;
using UserSettings.ServerSpecific;

namespace AntiSLCrush
{
    // Limits the size of ability and item commands, and the rate of every message type per connection.
    // Main thread only.
    internal static class MessageLimiter
    {
        // SCP attacks, MicroHID and the marshmallow man read targets until the command ends. This is enough for more than 100.
        private const int MaxCommandSize = 1024;

        // IDs, role and length in front of the command.
        private const int MaxCommandHeaderSize = 16;

        private const double Rate = 300;
        private const double Burst = 2000;

        // For messages that are sent every frame.
        private const double FrameRate = 1000;
        private const double FrameBurst = 5000;

        private static readonly ConditionalWeakTable<NetworkConnectionToClient, Dictionary<ushort, Bucket>> Buckets = new();
        private static readonly Stopwatch Clock = Stopwatch.StartNew();

        private sealed class Bucket
        {
            public double Tokens;
            public double LastTime;
        }

        // Returns the reason to disconnect the client, or null.
        internal static string Check(NetworkConnectionToClient connection, ushort id, int size)
        {
            if (size > MaxCommandSize + MaxCommandHeaderSize && (id == NetworkMessageId<SubroutineMessage>.Id || id == NetworkMessageId<AutosyncMessage>.Id))
                return $"command is too big, size={size}";

            bool everyFrame = id == NetworkMessageId<FpcFromClientMessage>.Id
                || id == NetworkMessageId<SubroutineMessage>.Id
                || id == NetworkMessageId<SSSClientResponse>.Id;

            double rate = everyFrame ? FrameRate : Rate;
            double burst = everyFrame ? FrameBurst : Burst;
            double now = Clock.Elapsed.TotalSeconds;

            Dictionary<ushort, Bucket> buckets = Buckets.GetOrCreateValue(connection);

            if (!buckets.TryGetValue(id, out Bucket bucket))
            {
                // Unknown messages disconnect the client anyway, so there is only one bucket for each real type.
                bucket = new Bucket { Tokens = burst, LastTime = now };
                buckets.Add(id, bucket);
            }

            bucket.Tokens = Math.Min(burst, bucket.Tokens + (now - bucket.LastTime) * rate);
            bucket.LastTime = now;

            if (bucket.Tokens < 1)
                return $"too many messages, id={id}";

            bucket.Tokens--;
            return null;
        }
    }
}
