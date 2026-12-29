// Copyright (c) 2026 ui_2506.
// Licensed under the ui_2506 Non-Commercial License.
// See LICENSE.md in the repository root for full license terms.

global using Logger = LabApi.Features.Console.Logger;

using AntiSLCrush.Patches;
using HarmonyLib;
using LabApi.Loader.Features.Plugins;
using LabApi.Loader.Features.Plugins.Enums;
using System;
using UnityEngine;
using Debug = UnityEngine.Debug;

namespace AntiSLCrush
{
    public sealed class Main : Plugin<Config>
    {
        public const string PluginName = "AntiSLCrush";

        public override string Name { get; } = PluginName;
        public override string Author { get; } = "ui_2506, modified by Rysik5318 with help from sickmane0";
        public override string Description { get; } = PluginName;
        public override Version Version { get; } = new Version(4, 9, 1);
        public override Version RequiredApiVersion { get; } = LabApi.Features.LabApiProperties.CurrentVersion;
        public override LoadPriority Priority { get; } = LoadPriority.Lowest;

        private static float _lastLogTime = 0;
        private static readonly Harmony _harmony = new(PluginName);

        public override void Enable()
        {
            OnMessageReceivedPatch.SetDurations(Config.AttackBanSeconds, Config.UnknownConnectionBanSeconds);

            _harmony.PatchAll();
            PatchArrayReads();

            LabApi.Events.Handlers.ServerEvents.RoundRestarted += OnTransportDataPatch.Clear;
        }

        // Separate from PatchAll: it searches for its targets, and a failure must not disable the other patches.
        private static void PatchArrayReads()
        {
            try
            {
                int count = ReadArrayPatch.Apply(_harmony);

                if (count > 0)
                    Logger.Info($"ReadArray/ReadList patched, methods: {count}.");
                else
                    Logger.Error("ReadArray/ReadList patch NOT applied: no methods found.");
            }
            catch (Exception e)
            {
                Logger.Error($"ReadArray/ReadList patch NOT applied completely: {e}");
            }
        }

        public override void Disable()
        {
            _harmony.UnpatchAll(_harmony.Id);

            LabApi.Events.Handlers.ServerEvents.RoundRestarted -= OnTransportDataPatch.Clear;

            OnTransportDataPatch.Clear();
            OnMessageReceivedPatch.Clear();
        }

        internal static void Log(string message, bool isError = false)
        {
            Debug.LogWarning(message);

            if (isError && _lastLogTime + 1 < Time.time)
            {
                Logger.Error(message);
                _lastLogTime = Time.time;
            }
            else
            {
                Logger.Debug(message, Config.Instance.Debug);
            }
        }
    }
}