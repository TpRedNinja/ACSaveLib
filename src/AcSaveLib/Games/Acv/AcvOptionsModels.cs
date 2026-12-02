using System.Collections.Generic;
using AcSaveLib.Stream;

namespace AcSaveLib.Games.Acv
{
    /// <summary>Contents of a Valhalla options save (PlayerOptionsSaveData). Enum options hold the low 32 bits. Other blocks stay in the node tree.</summary>
    public sealed class AcvOptionsData
    {
        public bool DisplaySubtitles { get; private set; }
        public bool DisplaySubtitlesCharacter { get; private set; }
        public ulong LastConsoleLanguage { get; private set; }
        public ulong SoundLanguage { get; private set; }
        public ulong SubtitlesLanguage { get; private set; }
        public ulong TextLanguage { get; private set; }
        public float MasterVolume { get; private set; }
        public float MusicVolume { get; private set; }
        public float VoiceVolume { get; private set; }
        public float SoundFxVolume { get; private set; }
        public float FoleySoundFxVolume { get; private set; }
        public float AmbienceSoundFxVolume { get; private set; }
        public float CameraHorizontalAxisSensitivity { get; private set; }
        public float CameraVerticalAxisSensitivity { get; private set; }
        public bool InvertCameraHorizontalAxis { get; private set; }
        public bool InvertCameraVerticalAxis { get; private set; }
        public uint MouseSensitivityIndex { get; private set; }
        public uint MouseAimSensitivityIndex { get; private set; }
        public uint MouseAccelerationIndex { get; private set; }
        public bool EnableMouseAcceleration { get; private set; }
        public uint CameraInserts { get; private set; }
        public uint Brightness { get; private set; }
        public uint Contrast { get; private set; }
        public bool CrouchToggle { get; private set; }
        public bool AimToggle { get; private set; }
        public bool KmShieldToggle { get; private set; }
        public bool KmWalkToggle { get; private set; }
        public bool EnableCameraShake { get; private set; }
        public uint DifficultyMode { get; private set; }
        public bool GuidedMode { get; private set; }
        public bool Blood { get; private set; }
        public bool EnableHdr { get; private set; }
        public float HdrMaxLuminance { get; private set; }
        public bool PhotoMode { get; private set; }
        public ulong AimAssistOption { get; private set; }
        public ulong HudPreset { get; private set; }
        public bool EnableHudUpdates { get; private set; }
        public bool EnableTargetLock { get; private set; }
        public float SafeFrameModifier { get; private set; }
        /// <summary>Number of AccomplishmentEntries in the options save.</summary>
        public int AccomplishmentCount { get; private set; }

        public static AcvOptionsData From(List<Node> root)
        {
            var r = new AcvOptionsData();
            foreach (var n in root)
            {
                var p = new Props(n.Children);
                switch (n.Name)
                {
                    case "PlayerOptionsSaveData" when p.Get("DisplaySubtitles") != null:
                        r.DisplaySubtitles = p.Bool("DisplaySubtitles"); r.DisplaySubtitlesCharacter = p.Bool("DisplaySubtitlesCharacter");
                        r.LastConsoleLanguage = p.U64("LastConsoleLanguage"); r.SoundLanguage = p.U64("SoundLanguage"); r.SubtitlesLanguage = p.U64("SubtitlesLanguage"); r.TextLanguage = p.U64("TextLanguage");
                        r.MasterVolume = p.Float("MasterVolume"); r.MusicVolume = p.Float("MusicVolume"); r.VoiceVolume = p.Float("VoiceVolume"); r.SoundFxVolume = p.Float("SoundFXVolume");
                        r.FoleySoundFxVolume = p.Float("FoleySoundFXVolume"); r.AmbienceSoundFxVolume = p.Float("AmbienceSoundFXVolume");
                        r.CameraHorizontalAxisSensitivity = p.Float("CameraHorizontalAxisSensitivity"); r.CameraVerticalAxisSensitivity = p.Float("CameraVerticalAxisSensitivity");
                        r.InvertCameraHorizontalAxis = p.Bool("InvertCameraHorizontalAxis"); r.InvertCameraVerticalAxis = p.Bool("InvertCameraVerticalAxis");
                        r.MouseSensitivityIndex = p.U32("MouseSensitivityIndex"); r.MouseAimSensitivityIndex = p.U32("MouseAimSensitivityIndex"); r.MouseAccelerationIndex = p.U32("MouseAccelerationIndex");
                        r.EnableMouseAcceleration = p.Bool("EnableMouseAcceleration"); r.CameraInserts = p.U32("CameraInserts"); r.Brightness = p.U32("Brightness"); r.Contrast = p.U32("Contrast");
                        r.CrouchToggle = p.Bool("CrouchToggle"); r.AimToggle = p.Bool("AimToggle"); r.KmShieldToggle = p.Bool("KMShieldToggle"); r.KmWalkToggle = p.Bool("KMWalkToggle");
                        r.EnableCameraShake = p.Bool("EnableCameraShake"); r.DifficultyMode = p.Enum("DifficultyMode"); r.GuidedMode = p.Bool("GuidedMode"); r.Blood = p.Bool("Blood");
                        r.EnableHdr = p.Bool("EnableHDR"); r.HdrMaxLuminance = p.Float("HDRMaxLuminance"); r.PhotoMode = p.Bool("PhotoMode"); r.AimAssistOption = p.U64("AimAssistOption");
                        r.HudPreset = p.U64("HUDPreset"); r.EnableHudUpdates = p.Bool("EnableHUDUpdates"); r.EnableTargetLock = p.Bool("EnableTargetLock"); r.SafeFrameModifier = p.Float("SafeFrameModifier");
                        break;
                    case "AccomplishmentManagerData": r.AccomplishmentCount = p.ElementCount("AccomplishmentEntries"); break;
                }
            }
            return r;
        }
    }
}
