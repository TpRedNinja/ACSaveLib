using System.Collections.Generic;
using AcSaveLib.Stream;

namespace AcSaveLib.Games.Aco
{
    /// <summary>Contents of an options save (slot 8 / 58 saves): PlayerOptionsSaveData, OnlineProfileSaveData and SinglePlayerOptionsSaveData.
    /// Unnamed keys stay in the node tree.</summary>
    public sealed class AcoOptionsData
    {
        public bool DisplaySubtitles { get; private set; }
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
        public bool Blood { get; private set; }
        public ulong HudPreset { get; private set; }
        public bool HudUpdatesDisabled { get; private set; }
        public bool HighlightEffectsHidden { get; private set; }
        public uint UplayActions { get; private set; }
        public uint UplayUlcRewards { get; private set; }
        public bool UplayWelcomeDone { get; private set; }
        public bool UplayWelcomeBackDone { get; private set; }
        public uint LastNewsSeen { get; private set; }
        public bool FlyingMachineControls { get; private set; }
        public bool InvertCannonHorizontalOnlyCameraControls { get; private set; }
        public bool InvertCannonVerticalOnlyCameraControls { get; private set; }

        public static AcoOptionsData From(List<Node> root)
        {
            var r = new AcoOptionsData();
            foreach (var n in root)
            {
                var p = new Props(n.Children);
                switch (n.Name)
                {
                    case "PlayerOptionsSaveData" when p.Get("DisplaySubtitles") != null:
                        r.DisplaySubtitles = p.Bool("DisplaySubtitles"); r.LastConsoleLanguage = p.U64("LastConsoleLanguage"); r.SoundLanguage = p.U64("SoundLanguage");
                        r.SubtitlesLanguage = p.U64("SubtitlesLanguage"); r.TextLanguage = p.U64("TextLanguage"); r.SubtitlesBackground = p.Bool("SubtitlesBackground");
                        r.MusicVolume = p.Float("MusicVolume"); r.VoiceVolume = p.Float("VoiceVolume"); r.SoundFxVolume = p.Float("SoundFXVolume"); r.Vibration = p.Bool("Vibration");
                        r.CameraHorizontalAxisSensitivity = p.Float("CameraHorizontalAxisSensitivity"); r.CameraVerticalAxisSensitivity = p.Float("CameraVerticalAxisSensitivity");
                        r.InvertCameraHorizontalAxis = p.Bool("InvertCameraHorizontalAxis"); r.InvertCameraVerticalAxis = p.Bool("InvertCameraVerticalAxis");
                        r.InvertAimingCameraHorizontalAxis = p.Bool("InvertAimingCameraHorizontalAxis"); r.InvertAimingCameraVerticalAxis = p.Bool("InvertAimingCameraVerticalAxis");
                        r.CameraInserts = p.U32("CameraInserts"); r.Brightness = p.U32("Brightness"); r.Blood = p.Bool("Blood");
                        r.HudPreset = p.U64("HUDPreset"); r.HudUpdatesDisabled = p.Bool("HUDUpdatesDisabled"); r.HighlightEffectsHidden = p.Bool("HighlightEffectsHidden");
                        break;
                    case "OnlineProfileSaveData":
                        r.UplayActions = p.U32("UplayActions"); r.UplayUlcRewards = p.U32("UplayULCRewards"); r.UplayWelcomeDone = p.Bool("UplayWelcomeDone");
                        r.UplayWelcomeBackDone = p.Bool("UplayWelcomeBackDone"); r.LastNewsSeen = p.U32("LastNewsSeen");
                        break;
                    case "SinglePlayerOptionsSaveData":
                        r.FlyingMachineControls = p.Bool("FlyingMachineControls");
                        r.InvertCannonHorizontalOnlyCameraControls = p.Bool("InvertCannonHorizontalOnlyCameraControls");
                        r.InvertCannonVerticalOnlyCameraControls = p.Bool("InvertCannonVerticalOnlyCameraControls");
                        break;
                }
            }
            return r;
        }
    }
}
