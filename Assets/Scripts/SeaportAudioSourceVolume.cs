using UnityEngine;

public enum SeaportAudioCategory
{
    Music,
    Sfx
}

[DisallowMultipleComponent]
[RequireComponent(typeof(AudioSource))]
public class SeaportAudioSourceVolume : MonoBehaviour
{
    private AudioSource audioSource;
    private SeaportAudioCategory category;
    private float baseVolume;
    private bool initialized;

    public SeaportAudioCategory Category => category;

    public float BaseVolume
    {
        get
        {
            Initialize();
            return baseVolume;
        }
        set
        {
            Initialize();
            baseVolume = Mathf.Max(0f, value);
            ApplyVolume();
        }
    }

    private void Awake()
    {
        Initialize();
        SeaportAudioSettings.Register(this);
    }

    private void OnDestroy()
    {
        SeaportAudioSettings.Unregister(this);
    }

    public void Configure(SeaportAudioCategory audioCategory)
    {
        Initialize();
        category = audioCategory;
        SeaportAudioSettings.Register(this);
    }

    internal void ApplyVolume()
    {
        Initialize();
        audioSource.volume = baseVolume * SeaportAudioSettings.GetCategoryGain(category);
    }

    private void Initialize()
    {
        if (initialized)
        {
            return;
        }

        audioSource = GetComponent<AudioSource>();
        baseVolume = audioSource.volume;
        initialized = true;
    }
}