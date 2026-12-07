using System;
using System.Collections;
using System.IO;
using System.Linq;
using System.Reflection;
<<<<<<< HEAD
=======
using BepInEx.Unity.IL2CPP.Utils;
>>>>>>> ec0d51f075e6072c9568c60896f7ac64c937df41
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
<<<<<<< HEAD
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
=======
        private static AssetBundle _musicBundle;
        private static AudioClip[] _customMusicClips;
        private static bool _isInitialized;

        public static bool IsInitialized => _isInitialized;
        public static AudioClip[] CustomMusicClips => _customMusicClips;
        private static AudioClip[] _playlist;
        public static AudioClip[] Playlist => _playlist;
>>>>>>> ec0d51f075e6072c9568c60896f7ac64c937df41

        public static bool LoadMusicBundle()
        {
            if (_isInitialized)
                return _customMusicClips != null && _customMusicClips.Length > 0;

<<<<<<< HEAD
            _isInitialized = true;
            PackTrackCount = 0;

=======
>>>>>>> ec0d51f075e6072c9568c60896f7ac64c937df41
            try
            {
                string modPath = Path.GetDirectoryName(Assembly.GetExecutingAssembly().Location);
                if (string.IsNullOrEmpty(modPath))
                {
<<<<<<< HEAD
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
=======
                    _isInitialized = true;
                    return false;
                }

                string bundlePath = Path.Combine(modPath, "Resources", "music.bundle");

                if (!File.Exists(bundlePath))
                {
                    Plugin.LogSource.LogWarning($"Music bundle not found: {bundlePath}.");
                    _isInitialized = true;
                    return false;
                }

                _musicBundle = AssetBundle.LoadFromFile(bundlePath);

                if (!_musicBundle)
                {
                    Plugin.LogSource.LogError($"Failed to load music bundle: {bundlePath}");
                    _isInitialized = true;
                    return false;
                }

                Il2CppSystem.Type audioClipType = Il2CppType.From(typeof(AudioClip));
                var assets = _musicBundle.LoadAllAssets(audioClipType);
>>>>>>> ec0d51f075e6072c9568c60896f7ac64c937df41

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

<<<<<<< HEAD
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
=======
                _customMusicClips = clips.ToArray();

                if (_customMusicClips.Length == 0)
                {
                    Plugin.LogSource.LogWarning("Music bundle contains NO AudioClip assets.");
                    _isInitialized = true;
                    return false;
                }

                Plugin.LogSource.LogInfo($"Loaded {_customMusicClips.Length} custom music tracks");
                _isInitialized = true;
                return true;
            }
            catch (Exception ex)
            {
                Plugin.LogSource.LogError($"Error loading music bundle: {ex}");
                _isInitialized = true;
                return false;
            }
        }

        // Both deprecated
        public static bool BuildPlaylist(AudioClip[] vanillaMusic, bool customOnly)
        {
            if (_customMusicClips == null || _customMusicClips.Length == 0)
                return false;

            if (customOnly)
            {
                _playlist = _customMusicClips
                    .OrderBy(x => UnityEngine.Random.value)
                    .ToArray();
            }
            else
            {
                _playlist = vanillaMusic
                    .Concat(_customMusicClips)
                    .OrderBy(x => UnityEngine.Random.value)
                    .ToArray();
            }

            return _playlist.Length > 0;
        }

        public static AudioClip[] GetCombinedPlaylist(AudioClip[] vanillaMusic, bool customOnly)
        {
            if (_customMusicClips == null || _customMusicClips.Length == 0)
                return vanillaMusic ?? Array.Empty<AudioClip>();

            if (vanillaMusic == null || vanillaMusic.Length == 0)
                return customOnly ? _customMusicClips : Array.Empty<AudioClip>();

            if (customOnly)
                return _customMusicClips.OrderBy(x => UnityEngine.Random.value).ToArray();

            return vanillaMusic
                .Concat(_customMusicClips)
                .OrderBy(x => UnityEngine.Random.value)
                .ToArray();
        }

        public static void SetPlaylist(AudioClip[] playlist)
        {
            _playlist = playlist;
>>>>>>> ec0d51f075e6072c9568c60896f7ac64c937df41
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
<<<<<<< HEAD
            return AccessTools.Method(typeof(GUISounds), nameof(GUISounds.PlayMenuAudio));
=======
            return AccessTools.Method(typeof(GUISounds), nameof(GUISounds.PlayMenuBackgroundMusic));
>>>>>>> ec0d51f075e6072c9568c60896f7ac64c937df41
        }

        [PatchPrefix]
        private static bool Prefix(GUISounds __instance)
        {
            try
            {
<<<<<<< HEAD
                MusicManager.ApplyMenuMusicOverlay(__instance);
=======
                if (!MusicManager.IsInitialized && !MusicManager.LoadMusicBundle())
                    return true;

                if (MusicManager.CustomMusicClips == null || MusicManager.CustomMusicClips.Length == 0)
                    return true;

                // Read via interop property
                Il2CppReferenceArray<AudioClip> vanillaArr = __instance._mainMenuMusic;

                if (vanillaArr == null)
                {
                    Plugin.LogSource.LogWarning("_mainMenuMusic is null (Init not done yet?).");
                    return true;
                }

                AudioClip[] vanilla = vanillaArr.ToArray();

                if (vanilla.Length == 0)
                {
                    Plugin.LogSource.LogWarning("_mainMenuMusic is empty.");
                    return true;
                }

                if (MusicManager.Playlist == null)
                {
                    AudioClip[] combined = Plugin.CustomOnly.Value
                        ? MusicManager.CustomMusicClips
                            .OrderBy(_ => UnityEngine.Random.value).ToArray()
                        : vanilla
                            .Concat(MusicManager.CustomMusicClips)
                            .OrderBy(_ => UnityEngine.Random.value).ToArray();

                    MusicManager.SetPlaylist(combined);

                    var newArr = new Il2CppReferenceArray<AudioClip>(combined.Length);
                    for (int i = 0; i < combined.Length; i++)
                        newArr[i] = combined[i];

                    __instance._mainMenuMusic = newArr;

                    Plugin.LogSource.LogInfo(
                        $"Installed playlist: {combined.Length} tracks " +
                        $"({MusicManager.CustomMusicClips.Length} custom, {vanilla.Length} vanilla).");
                }

                return true;
>>>>>>> ec0d51f075e6072c9568c60896f7ac64c937df41
            }
            catch (Exception ex)
            {
                Plugin.LogSource.LogError($"Error in MenuMusicPlayPatch: {ex}");
<<<<<<< HEAD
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
=======
                return true;
>>>>>>> ec0d51f075e6072c9568c60896f7ac64c937df41
            }
        }
    }

<<<<<<< HEAD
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
=======
    public class StopMenuBackgroundMusicWithDelayPatch : ModulePatch
    {
        protected override MethodBase GetTargetMethod()
        {
            return AccessTools.Method(typeof(GUISounds), nameof(GUISounds.StopMenuBackgroundMusicWithDelay));
        }

        [PatchPrefix]
        private static bool Prefix(GUISounds __instance, float transitionTime, Action callback)
        {
            if (!MusicManager.IsInitialized || MusicManager.CustomMusicClips == null ||
                MusicManager.CustomMusicClips.Length == 0)
>>>>>>> ec0d51f075e6072c9568c60896f7ac64c937df41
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
<<<<<<< HEAD
                Plugin.LogSource.LogError($"Error in StopMenuAudioPatch: {ex}");
=======
                Plugin.LogSource.LogError($"Error in StopMenuBackgroundMusicWithDelayPatch: {ex}");
>>>>>>> ec0d51f075e6072c9568c60896f7ac64c937df41
                return true;
            }
        }

<<<<<<< HEAD
        private static IEnumerator DelayedCallback(float delay, Il2CppSystem.Action callback)
=======
        private static IEnumerator DelayedCallback(float delay, Action callback)
>>>>>>> ec0d51f075e6072c9568c60896f7ac64c937df41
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

<<<<<<< HEAD
    public class PlayMenuAudioDelayedPatch : ModulePatch
    {
        protected override MethodBase GetTargetMethod()
        {
            return AccessTools.Method(typeof(GUISounds), nameof(GUISounds.PlayMenuAudioDelayed));
=======
    public class PlayMenuBackgroundMusicDelayedPatch : ModulePatch
    {
        protected override MethodBase GetTargetMethod()
        {
            return AccessTools.Method(typeof(GUISounds), nameof(GUISounds.PlayMenuBackgroundMusicDelayed));
>>>>>>> ec0d51f075e6072c9568c60896f7ac64c937df41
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
<<<<<<< HEAD
                Plugin.LogSource.LogError($"Error in PlayMenuAudioDelayedPatch: {ex}");
=======
                Plugin.LogSource.LogError($"Error in PlayMenuBackgroundMusicDelayedPatch: {ex}");
>>>>>>> ec0d51f075e6072c9568c60896f7ac64c937df41
                return true;
            }
        }

        private static IEnumerator DelayedPlayMusic(GUISounds instance, float delay, Il2CppSystem.Action callback)
        {
            yield return new WaitForSeconds(delay);
<<<<<<< HEAD
            instance.PlayMenuAudio();
            callback?.Invoke();
        }
    }
}
=======
            instance.PlayMenuBackgroundMusic();
            callback?.Invoke();
        }
    }
}
>>>>>>> ec0d51f075e6072c9568c60896f7ac64c937df41
