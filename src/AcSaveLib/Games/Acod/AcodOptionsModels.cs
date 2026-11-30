using System.Collections.Generic;
using AcSaveLib.Stream;

namespace AcSaveLib.Games.Acod
{
    /// <summary>Contents of an Odyssey options save: PlayerOptionsSaveData, UIProfileSaveData, OnlineProfileSaveData and AccomplishmentManagerData.
    /// Unnamed keys stay in the node tree.</summary>
    public sealed class AcodOptionsData
    {
        public bool DisplaySubtitles { get; private set; }
        public bool DisplaySubtitlesCharacter { get; private set; }
        public uint SubtitlesFontSize { get; private set; }
        public ulong LastConsoleLanguage { get; private set; }
        public ulong SoundLanguage { get; private set; }
        public ulong SubtitlesLanguage { get; private set; }
        public ulong TextLanguage { get; private set; }
        public bool SubtitlesBackground { get; private set; }
        public float MusicVolume { get; private set; }
        public float VoiceVolume { get; private set; }
        public float SoundFxVolume { get; private set; }
        public bool Vibration { get; private set; }
        public float CameraHorizontalAxisSensitivity { get; private set; }
        public float CameraVerticalAxisSensitivity { get; private set; }
        public bool InvertCameraHorizontalAxis { get; private set; }
        public bool InvertCameraVerticalAxis { get; private set; }
        public bool InvertAimingCameraHorizontalAxis { get; private set; }
        public bool InvertAimingCameraVerticalAxis { get; private set; }
        public uint CameraInserts { get; private set; }
        public uint Brightness { get; private set; }
        public uint PadControlSchemePresetIndex { get; private set; }
        public bool KmCrouchToggle { get; private set; }
        public bool KmShieldToggle { get; private set; }
        public bool KmWalkToggle { get; private set; }
        public bool KmAimToggle { get; private set; }
        public bool Blood { get; private set; }
        public bool EnableHdr { get; private set; }
        public float HdrPaperWhite { get; private set; }
        public float HdrMaxLuminance { get; private set; }
        public bool ShowDamageDealtNumber { get; private set; }
        public bool PhotoMode { get; private set; }
        public ulong AimAssistOption { get; private set; }
        public bool GuidedMode { get; private set; }
        public ulong HudPreset { get; private set; }
        public bool EnableHudUpdates { get; private set; }
        public bool EnableUnderwaterOxygenGauge { get; private set; }
        public bool EnableTargetLock { get; private set; }
        public bool EnableDetectionFeedback { get; private set; }
        public bool EnableEnemyProximityFeedback { get; private set; }
        public float SafeFrameModifier { get; private set; }
        public bool TitleScreenPreviouslyAccessed { get; private set; }
        public bool FirstBootFlowComplete { get; private set; }
        public ulong UplayActions { get; private set; }
        public uint UplayUlcRewards { get; private set; }
        public bool UplayWelcomeDone { get; private set; }
        public bool UplayWelcomeBackDone { get; private set; }
        public uint LastNewsSeen { get; private set; }
        /// <summary>Number of AccomplishmentEntries in the options save (0 in all saves read).</summary>
        public int AccomplishmentCount { get; private set; }

        public static AcodOptionsData From(List<Node> root)
        {
            var r = new AcodOptionsData();
            foreach (var n in root)
            {
                var p = new Props(n.Children);
                switch (n.Name)
                {
                    case "PlayerOptionsSaveData" when p.Get("DisplaySubtitles") != null:
                        r.DisplaySubtitles = p.Bool("DisplaySubtitles"); r.DisplaySubtitlesCharacter = p.Bool("DisplaySubtitlesCharacter"); r.SubtitlesFontSize = p.U32("SubtitlesFontSize");
                        r.LastConsoleLanguage = p.U64("LastConsoleLanguage"); r.SoundLanguage = p.U64("SoundLanguage"); r.SubtitlesLanguage = p.U64("SubtitlesLanguage"); r.TextLanguage = p.U64("TextLanguage");
                        r.SubtitlesBackground = p.Bool("SubtitlesBackground"); r.MusicVolume = p.Float("MusicVolume"); r.VoiceVolume = p.Float("VoiceVolume"); r.SoundFxVolume = p.Float("SoundFXVolume");
                        r.Vibration = p.Bool("Vibration");
                        r.CameraHorizontalAxisSensitivity = p.Float("CameraHorizontalAxisSensitivity"); r.CameraVerticalAxisSensitivity = p.Float("CameraVerticalAxisSensitivity");
                        r.InvertCameraHorizontalAxis = p.Bool("InvertCameraHorizontalAxis"); r.InvertCameraVerticalAxis = p.Bool("InvertCameraVerticalAxis");
                        r.InvertAimingCameraHorizontalAxis = p.Bool("InvertAimingCameraHorizontalAxis"); r.InvertAimingCameraVerticalAxis = p.Bool("InvertAimingCameraVerticalAxis");
                        r.CameraInserts = p.U32("CameraInserts"); r.Brightness = p.U32("Brightness"); r.PadControlSchemePresetIndex = p.U32("PadControlSchemePresetIndex");
                        r.KmCrouchToggle = p.Bool("KMCrouchToggle"); r.KmShieldToggle = p.Bool("KMShieldToggle"); r.KmWalkToggle = p.Bool("KMWalkToggle"); r.KmAimToggle = p.Bool("KMAimToggle");
                        r.Blood = p.Bool("Blood"); r.EnableHdr = p.Bool("EnableHDR"); r.HdrPaperWhite = p.Float("HDRPaperWhite"); r.HdrMaxLuminance = p.Float("HDRMaxLuminance");
                        r.ShowDamageDealtNumber = p.Bool("ShowDamageDealtNumber"); r.PhotoMode = p.Bool("PhotoMode"); r.AimAssistOption = p.U64("AimAssistOption"); r.GuidedMode = p.Bool("GuidedMode");
                        r.HudPreset = p.U64("HUDPreset"); r.EnableHudUpdates = p.Bool("EnableHUDUpdates"); r.EnableUnderwaterOxygenGauge = p.Bool("EnableUnderwaterOxygenGauge");
                        r.EnableTargetLock = p.Bool("EnableTargetLock"); r.EnableDetectionFeedback = p.Bool("EnableDetectionFeedback"); r.EnableEnemyProximityFeedback = p.Bool("EnableEnemyProximityFeedback");
                        r.SafeFrameModifier = p.Float("SafeFrameModifier");
                        break;
                    case "UIProfileSaveData":
                        r.TitleScreenPreviouslyAccessed = p.Bool("TitleScreenPreviouslyAccessed"); r.FirstBootFlowComplete = p.Bool("FirstBootFlowComplete");
                        break;
                    case "OnlineProfileSaveData":
                        r.UplayActions = p.U64("UplayActions"); r.UplayUlcRewards = p.U32("UplayULCRewards"); r.UplayWelcomeDone = p.Bool("UplayWelcomeDone");
                        r.UplayWelcomeBackDone = p.Bool("UplayWelcomeBackDone"); r.LastNewsSeen = p.U32("LastNewsSeen");
                        break;
                    case "AccomplishmentManagerData": r.AccomplishmentCount = p.ElementCount("AccomplishmentEntries"); break;
                }
            }
            return r;
        }
    }
}
