using BepInEx;
using BepInEx.Configuration;
using BepInEx.Logging;
using BepInEx.Unity.IL2CPP;
using MusicExtender.Patches;

namespace MusicExtender
{
    [BepInPlugin("com.harmonyzt.MusicExtender", "MusicExtender", "2.0.0")]
    public class Plugin : BasePlugin
    {
        public static ManualLogSource LogSource;
        public static ConfigEntry<bool> CustomOnly;
        public static ConfigEntry<bool> PlayInHideout;
        public static ConfigEntry<bool> PlayCustomPacks;

        public override void Load()
        {
            LogSource = Log;

            CustomOnly = Config.Bind("Music", "Custom Music Only", false,
                "REQUIRES RESTART. When enabled, only custom music will play. " + "When disabled, custom music is mixed with the vanilla music.");

            PlayInHideout = Config.Bind("Music", "Play in Hideout", false, "Will keep playing music once you enter hideout.");

            PlayCustomPacks = Config.Bind("Music", "Play Custom Music Packs", true,
                "REQUIRES RESTART. Play music packs added by addons in the 'Custom' folder inside Resources. " + "Disable to use only the tracks shipped with this mod.");

            new MenuMusicPlayPatch().Enable();
            new MenuMusicBasePatch().Enable();
            new StopMenuAudioPatch().Enable();
            new PlayMenuAudioDelayedPatch().Enable();

            // Keep this disabled unless pause/hideout music handling is needed.
            // new HideoutMusicPatch().Enable();

            LogSource.LogInfo("Music Extender is loaded.");
        }

        public override bool Unload()
        {
            return true;
        }
    }
}
