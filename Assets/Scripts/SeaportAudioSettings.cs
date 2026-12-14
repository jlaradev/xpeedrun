using System.Collections.Generic;
using Unity.Scripting.LifecycleManagement;
using UnityEngine;

[NoAutoStaticsCleanup]
public static class SeaportAudioSettings
{
    private const string MasterVolumeKey = "Seaport.Audio.Master";
    private const string MusicVolumeKey = "Seaport.Audio.Music";
    private const string SfxVolumeKey = "Seaport.Audio.Sfx";

    private static readonly HashSet<SeaportAudioSourceVolume> audioSources = new();
    private static bool initialized;
    private static float masterVolume = 1f;
    private static float musicVolume = 1f;
    private static float sfxVolume = 1f;

    public static float MasterVolume
    {
        get
        {
            EnsureInitialized();
            return masterVolume;
        }
    }

    public static float MusicVolume
    {
        get
        {
            EnsureInitialized();
            return musicVolume;
        }
    }

    public static float SfxVolume
    {
        get
        {
            EnsureInitialized();
            return sfxVolume;
        }
    }

    [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
    private static void ResetStatics()
    {
        initialized = false;
        audioSources.Clear();
    }

    [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.BeforeSceneLoad)]
    private static void InitializeBeforeSceneLoad()
    {
        EnsureInitialized();
    }

    public static void SetMasterVolume(float value)
    {
        EnsureInitialized();
        masterVolume = Mathf.Clamp01(value);
        PlayerPrefs.SetFloat(MasterVolumeKey, masterVolume);
        AudioListener.volume = ToLinearGain(masterVolume);
    }

    public static void SetMusicVolume(float value)
    {
        EnsureInitialized();
        musicVolume = Mathf.Clamp01(value);
        PlayerPrefs.SetFloat(MusicVolumeKey, musicVolume);
        RefreshAudioSources(SeaportAudioCategory.Music);
    }

    public static void SetSfxVolume(float value)
    {
        EnsureInitialized();
        sfxVolume = Mathf.Clamp01(value);
        PlayerPrefs.SetFloat(SfxVolumeKey, sfxVolume);
        RefreshAudioSources(SeaportAudioCategory.Sfx);
    }

    public static void Save()
    {
        PlayerPrefs.Save();
    }

    internal static float GetCategoryGain(SeaportAudioCategory category)
    {
        EnsureInitialized();
        return ToLinearGain(category == SeaportAudioCategory.Music ? musicVolume : sfxVolume);
    }

    internal static void Register(SeaportAudioSourceVolume audioSource)
    {
        EnsureInitialized();
        audioSources.Add(audioSource);
        audioSource.ApplyVolume();
    }

    internal static void Unregister(SeaportAudioSourceVolume audioSource)
    {
        audioSources.Remove(audioSource);
    }

    private static void EnsureInitialized()
    {
        if (initialized)
        {
            return;
        }

        masterVolume = Mathf.Clamp01(PlayerPrefs.GetFloat(MasterVolumeKey, 1f));
        musicVolume = Mathf.Clamp01(PlayerPrefs.GetFloat(MusicVolumeKey, 1f));
        sfxVolume = Mathf.Clamp01(PlayerPrefs.GetFloat(SfxVolumeKey, 1f));
        initialized = true;
        AudioListener.volume = ToLinearGain(masterVolume);
    }

    private static float ToLinearGain(float value)
    {
        return Mathf.Clamp01(value);
    }

    private static void RefreshAudioSources(SeaportAudioCategory category)
    {
        foreach (var audioSource in audioSources)
        {
            if (audioSource != null && audioSource.Category == category)
            {
                audioSource.ApplyVolume();
            }
        }
    }
}