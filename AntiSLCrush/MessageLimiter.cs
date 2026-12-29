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
    // Limits the size of ability and item commands, the rate of every message type per connection,
    // and the time that the main thread spends on the messages of one connection.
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

        // Both must be exceeded. The longest message is not counted, it can be a slow command of an admin.
        private const int MinMessagesForTimeLimit = 200;
        private const double MaxMilliseconds = 500;

        private static readonly ConditionalWeakTable<NetworkConnectionToClient, Dictionary<ushort, Bucket>> Buckets = new();
        private static readonly ConditionalWeakTable<NetworkConnectionToClient, TimeCounter> Times = new();
        private static readonly Stopwatch Clock = Stopwatch.StartNew();

        private sealed class Bucket
        {
            public double Tokens;
            public double LastTime;
        }

        private sealed class TimeCounter
        {
            public long WindowStart;
            public long Total;
            public long Longest;
            public int Messages;

            public double Milliseconds => (Total - Longest) * 1000.0 / Stopwatch.Frequency;
        }

        // Called after every message with the time it took, in ticks of the Stopwatch.
        internal static void AddTime(NetworkConnectionToClient connection, long elapsed)
        {
            TimeCounter counter = Times.GetOrCreateValue(connection);
            long now = Stopwatch.GetTimestamp();

            // The second does not include the time spent on these messages. Otherwise the slowest messages
            // would never reach the required number, because the second is over before that.
            if (now - counter.WindowStart - counter.Total - elapsed >= Stopwatch.Frequency)
            {
                counter.WindowStart = now - elapsed;
                counter.Total = 0;
                counter.Longest = 0;
                counter.Messages = 0;
            }

            counter.Total += elapsed;
            counter.Longest = Math.Max(counter.Longest, elapsed);
            counter.Messages++;
        }

        // Returns the reason to disconnect the client, or null.
        internal static string Check(NetworkConnectionToClient connection, ushort id, int size)
        {
            if (size > MaxCommandSize + MaxCommandHeaderSize && (id == NetworkMessageId<SubroutineMessage>.Id || id == NetworkMessageId<AutosyncMessage>.Id))
                return $"command is too big, size={size}";

            if (Times.TryGetValue(connection, out TimeCounter time) && time.Messages > MinMessagesForTimeLimit && time.Milliseconds > MaxMilliseconds)
                return $"messages take too much time, count={time.Messages}, time={time.Milliseconds:F0} ms";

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
