using Unity.Scripting.LifecycleManagement;
using UnityEngine;

[NoAutoStaticsCleanup]
public class SeaportMenuAudio : MonoBehaviour
{
    private static SeaportMenuAudio instance;

    private AudioSource audioSource;
    private AudioClip buttonClickClip;

    public static void Configure(AudioClip clickClip)
    {
        if (instance == null)
        {
            var menuAudioObject = new GameObject("Seaport Menu Audio");
            instance = menuAudioObject.AddComponent<SeaportMenuAudio>();
            DontDestroyOnLoad(menuAudioObject);
        }

        instance.buttonClickClip = clickClip;
    }

    public static void PlayButtonClick()
    {
        if (instance != null && instance.buttonClickClip != null)
        {
            instance.audioSource.PlayOneShot(instance.buttonClickClip);
        }
    }

    private void Awake()
    {
        instance = this;
        audioSource = gameObject.AddComponent<AudioSource>();
        audioSource.playOnAwake = false;
        audioSource.loop = false;
        audioSource.spatialBlend = 0f;
        audioSource.ignoreListenerPause = true;
        var volumeController = gameObject.AddComponent<SeaportAudioSourceVolume>();
        volumeController.Configure(SeaportAudioCategory.Sfx);
    }

    private void OnDestroy()
    {
        if (instance == this)
        {
            instance = null;
        }
    }
}