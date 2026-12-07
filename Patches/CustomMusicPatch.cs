using System;
using System.Collections;
using System.IO;
using System.Linq;
using System.Reflection;
using EFT.UI;
using HarmonyLib;
using UnityEngine;
using SPTushonka.Reflection.Patching;
using BepInEx.Unity.IL2CPP.Utils.Collections;
using Il2CppInterop.Runtime;
using Il2CppInterop.Runtime.InteropTypes.Arrays;
using Il2CppSystem.Collections.Generic;

namespace MusicExtender.Patches
{
    public static class MusicManager
    {
        private const string ResourcesFolder = "Resources";
        private const string CoreBundleName = "music.bundle";
        private const string CustomPacksFolder = "Custom";

        // Keep every loaded bundle alive
        private static readonly System.Collections.Generic.List<AssetBundle> LoadedBundles = new System.Collections.Generic.List<AssetBundle>();

        private static AudioClip[] _customMusicClips;
        private static bool _isInitialized;
        private static bool _menuOverlayApplied;

        public static bool IsInitialized => _isInitialized;
        public static AudioClip[] CustomMusicClips => _customMusicClips;
        public static int PackTrackCount { get; private set; }

        public static bool LoadMusicBundle()
        {
            if (_isInitialized)
                return _customMusicClips != null && _customMusicClips.Length > 0;

            _isInitialized = true;
            PackTrackCount = 0;

            try
            {
                string modPath = Path.GetDirectoryName(Assembly.GetExecutingAssembly().Location);
                if (string.IsNullOrEmpty(modPath))
                {
                    Plugin.LogSource.LogError("Could not resolve the MusicExtender plugin folder.");
                    return false;
                }

                string resourcesPath = Path.Combine(modPath, ResourcesFolder);
                var clips = new List<AudioClip>();

                AudioClip[] coreClips = LoadClips(Path.Combine(resourcesPath, CoreBundleName));
                if (coreClips != null)
                    AddClips(clips, coreClips);

                if (Plugin.PlayCustomPacks == null || Plugin.PlayCustomPacks.Value)
                    LoadCustomPacks(Path.Combine(resourcesPath, CustomPacksFolder), clips);

                if (clips.Count == 0)
                {
                    Plugin.LogSource.LogWarning("No custom music loaded. Falling back to vanilla music.");
                    return false;
                }

                _customMusicClips = clips.ToArray();

                int packTracks = PackTrackCount;
                Plugin.LogSource.LogInfo($"Loaded {clips.Count} custom music tracks " + $"({clips.Count - packTracks} bundled, {packTracks} from custom packs)");

                return true;
            }
            catch (Exception ex)
            {
                Plugin.LogSource.LogError($"Error loading custom music: {ex}");

                return false;
            }
        }

        private static void LoadCustomPacks(string packDirectory, List<AudioClip> destination)
        {
            if (!Directory.Exists(packDirectory))
                return;

            string[] bundleFiles;

            try
            {
                bundleFiles = Directory.GetFiles(packDirectory, "*.bundle", SearchOption.AllDirectories);
            }
            catch (Exception ex)
            {
                Plugin.LogSource.LogError($"Could not scan music packs in '{packDirectory}': {ex}");

                return;
            }

            if (bundleFiles.Length == 0)
            {
                Plugin.LogSource.LogInfo($"No custom music packs found in {packDirectory}.");

                return;
            }

            // Stable order so logs and clip order are reproducible between runs.
            Array.Sort(bundleFiles, StringComparer.OrdinalIgnoreCase);

            foreach (string bundleFile in bundleFiles)
            {
                AudioClip[] packClips = LoadClips(bundleFile);

                if (packClips == null)
                    continue;

                AddClips(destination, packClips);
                PackTrackCount += packClips.Length;

                Plugin.LogSource.LogDebug($"Loaded music pack '{Path.GetFileName(bundleFile)}' with {packClips.Length} tracks");
            }
        }

        private static void AddClips(List<AudioClip> destination, AudioClip[] clips)
        {
            for (int i = 0; i < clips.Length; i++)
            {
                if (clips[i] != null)
                    destination.Add(clips[i]);
            }
        }

        private static AudioClip[] LoadClips(string bundlePath)
        {
            if (!File.Exists(bundlePath))
            {
                Plugin.LogSource.LogWarning($"Music bundle not found: {bundlePath}");
                return null;
            }

            AssetBundle bundle = null;

            try
            {
                bundle = AssetBundle.LoadFromFile(bundlePath);

                if (!bundle)
                {
                    Plugin.LogSource.LogError($"Failed to load music bundle: {bundlePath}");
                    return null;
                }

                Il2CppSystem.Type audioClipType = Il2CppType.From(typeof(AudioClip));
                var assets = bundle.LoadAllAssets(audioClipType);

                var clips = new List<AudioClip>();
                if (assets != null)
                {
                    for (int i = 0; i < assets.Length; i++)
                    {
                        var obj = assets[i];
                        if (obj == null) continue;
                        var clip = obj.TryCast<AudioClip>();
                        if (clip != null) clips.Add(clip);
                    }
                }

                if (clips.Count == 0)
                {
                    Plugin.LogSource.LogWarning($"Bundle has no AudioClip assets: {bundlePath}");
                    bundle.Unload(true);
                    return null;
                }

                LoadedBundles.Add(bundle);
                return clips.ToArray();
            }
            catch (Exception ex)
            {
                Plugin.LogSource.LogError($"Error loading music bundle '{bundlePath}': {ex}");

                if (bundle != null)
                    bundle.Unload(true);

                return null;
            }
        }

        public static bool ApplyMenuMusicOverlay(GUISounds guiSounds, bool force = false)
        {
            if (guiSounds == null)
                return false;

            if (!_isInitialized && !LoadMusicBundle())
                return false;

            if (_customMusicClips == null || _customMusicClips.Length == 0)
                return false;

            if (_menuOverlayApplied && !force)
                return true;

            MenuMusicPlaylist menuPlaylist = guiSounds._menuPlaylist;
            if (menuPlaylist == null)
                return false;

            // The new menu playlist has a base playlist + an optional overlay (ok)
            EMenuPlaylistMode mode = Plugin.CustomOnly.Value ? EMenuPlaylistMode.Replace : EMenuPlaylistMode.Mix;

            guiSounds.SetMenuMusicOverlay(ToIl2CppArray(_customMusicClips), mode);

            AudioClip[] vanilla = menuPlaylist._baseTracks != null ? menuPlaylist._baseTracks.ToArray() : Array.Empty<AudioClip>();

            _menuOverlayApplied = true;

            Plugin.LogSource.LogInfo($"Installed custom menu music overlay: {_customMusicClips.Length} custom track(s), "
                                     + $"{vanilla.Length} vanilla base track(s), mode {mode}.");

            return true;
        }

        private static Il2CppReferenceArray<AudioClip> ToIl2CppArray(AudioClip[] clips)
        {
            return new Il2CppReferenceArray<AudioClip>(clips);
        }
    }

    public static class MusicFader
    {
        private static Coroutine _currentFadeCoroutine;

        public static void FadeAudioSource(AudioSource audioSource, float targetVolume, float duration, MonoBehaviour coroutineHost)
        {
            if (_currentFadeCoroutine != null)
            {
                coroutineHost.StopCoroutine(_currentFadeCoroutine);
                _currentFadeCoroutine = null;
            }

            _currentFadeCoroutine = coroutineHost.StartCoroutine(FadeCoroutine(audioSource, targetVolume, duration));
        }

        private static IEnumerator FadeCoroutine(AudioSource audioSource, float targetVolume, float duration)
        {
            if (!audioSource)
                yield break;

            float startVolume = audioSource.volume;
            float elapsed = 0f;

            while (elapsed < duration)
            {
                elapsed += Time.deltaTime;
                float t = elapsed / duration;
                audioSource.volume = Mathf.Lerp(startVolume, targetVolume, t);
                yield return null;
            }

            audioSource.volume = targetVolume;

            if (targetVolume <= 0.01f)
            {
                audioSource.Stop();
                audioSource.clip = null;
            }
        }
    }

    public class MenuMusicPlayPatch : ModulePatch
    {
        protected override MethodBase GetTargetMethod()
        {
            return AccessTools.Method(typeof(GUISounds), nameof(GUISounds.PlayMenuAudio));
        }

        [PatchPrefix]
        private static bool Prefix(GUISounds __instance)
        {
            try
            {
                MusicManager.ApplyMenuMusicOverlay(__instance);
            }
            catch (Exception ex)
            {
                Plugin.LogSource.LogError($"Error in MenuMusicPlayPatch: {ex}");
            }

            return true;
        }
    }

    public class MenuMusicBasePatch : ModulePatch
    {
        protected override MethodBase GetTargetMethod()
        {
            return AccessTools.Method(typeof(GUISounds), nameof(GUISounds.SetMenuMusicBase));
        }

        [PatchPostfix]
        private static void Postfix(GUISounds __instance)
        {
            try
            {
                MusicManager.ApplyMenuMusicOverlay(__instance, force: true);
            }
            catch (Exception ex)
            {
                Plugin.LogSource.LogError($"Error in MenuMusicBasePatch: {ex}");
            }
        }
    }

    public class StopMenuAudioPatch : ModulePatch
    {
        protected override MethodBase GetTargetMethod()
        {
            return AccessTools.Method(typeof(GUISounds), nameof(GUISounds.StopMenuAudio));
        }

        [PatchPrefix]
        private static bool Prefix(GUISounds __instance, float transitionTime, Il2CppSystem.Action callback)
        {
            if (!MusicManager.IsInitialized || MusicManager.CustomMusicClips == null || MusicManager.CustomMusicClips.Length == 0)
                return true;

            try
            {
                AudioSource audioSource = __instance._backgroundMusicAudioSource;

                __instance.StopAudioCallbackCoroutine();

                if (audioSource != null)
                    MusicFader.FadeAudioSource(audioSource, 0f, transitionTime, __instance);

                if (callback != null)
                    __instance.StartCoroutine(DelayedCallback(transitionTime, callback));

                return false;
            }
            catch (Exception ex)
            {
                Plugin.LogSource.LogError($"Error in StopMenuAudioPatch: {ex}");
                return true;
            }
        }

        private static IEnumerator DelayedCallback(float delay, Il2CppSystem.Action callback)
        {
            yield return new WaitForSeconds(delay);
            callback?.Invoke();
        }
    }

    // Keep music playing in hideout if enabled
    public class HideoutMusicPatch : ModulePatch
    {
        protected override MethodBase GetTargetMethod()
        {
            return AccessTools.Method(typeof(GUISounds), nameof(GUISounds.PauseMenuBackgroundMusic));
        }

        [PatchPrefix]
        private static bool Prefix()
        {
            return !Plugin.PlayInHideout.Value;
        }
    }

    public class PlayMenuAudioDelayedPatch : ModulePatch
    {
        protected override MethodBase GetTargetMethod()
        {
            return AccessTools.Method(typeof(GUISounds), nameof(GUISounds.PlayMenuAudioDelayed));
        }

        [PatchPrefix]
        private static bool Prefix(GUISounds __instance, float delay, Il2CppSystem.Action callback)
        {
            if (!MusicManager.IsInitialized && !MusicManager.LoadMusicBundle())
                return true;

            if (MusicManager.CustomMusicClips == null || MusicManager.CustomMusicClips.Length == 0)
                return true;

            try
            {
                // _playMusicDelayCoroutine is Il2CppSystem.Collections.IEnumerator
                Il2CppSystem.Collections.IEnumerator existing = __instance._playMusicDelayCoroutine;

                if (existing != null)
                {
                    __instance.StopCoroutine(existing);
                    __instance._playMusicDelayCoroutine = null;
                }

                __instance.StartCoroutine(DelayedPlayMusic(__instance, delay, callback).WrapToIl2Cpp());

                return false;
            }
            catch (Exception ex)
            {
                Plugin.LogSource.LogError($"Error in PlayMenuAudioDelayedPatch: {ex}");
                return true;
            }
        }

        private static IEnumerator DelayedPlayMusic(GUISounds instance, float delay, Il2CppSystem.Action callback)
        {
            yield return new WaitForSeconds(delay);
            instance.PlayMenuAudio();
            callback?.Invoke();
        }
    }
}
