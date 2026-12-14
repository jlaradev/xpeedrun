using System.Collections;
using Unity.Scripting.LifecycleManagement;
using UnityEngine;

[RequireComponent(typeof(AudioSource))]
[AutoStaticsCleanup]
public partial class SeaportAudio : MonoBehaviour
{
    [SerializeField] private AudioClip playerShotClip;
    [SerializeField] private AudioClip playerDeathClip;
    [SerializeField] private AudioClip playerDamageClip;
    [SerializeField] private AudioClip dogAttackClip;
    [SerializeField] private AudioClip flyerAttackClip;
    [SerializeField] private AudioClip enemyDeathClip;
    [SerializeField] private AudioClip bossMeleeClip;
    [SerializeField] private AudioClip doorCloseClip;
    [SerializeField] private AudioClip projectileShotClip;
    [SerializeField] private AudioClip mainRoomMusicClip;
    [SerializeField] private AudioClip bossRoomMusicClip;
    [SerializeField] private AudioClip victoryMusicClip;
    [SerializeField, Min(0.1f)] private float enemyDeathPitch = 1f;
    [SerializeField, Min(0.05f)] private float flyerAttackTailDuration = 0.65f;

    private AudioSource audioSource;
    private AudioSource musicAudioSource;
    private AudioSource playerDamageAudioSource;
    private AudioSource bossDogAttackAudioSource;
    private static AudioSource sharedProjectileAudioSource;
    private AudioSource flyerAudioSource;
    private SeaportAudioSourceVolume audioSourceVolume;
    private SeaportAudioSourceVolume musicAudioSourceVolume;
    private static SeaportAudioSourceVolume sharedProjectileAudioSourceVolume;
    private Coroutine musicFadeRoutine;
    private Coroutine victoryMusicStopRoutine;
    private bool bossMusicStarted;

    private const float MainRoomMusicVolume = 1f;
    private const float BossRoomTransitionMusicVolume = 0.3f;
    private const float MusicFadeDuration = 0.4f;
    private const float VictoryMusicDuration = 2.7f;
    private const float VictoryMusicFadeStart = 1.3f;
    private const float BossDogAttackPitch = 1.15f;
    private const float ShooterShotPitch = 0.7f;
    private const float BossShotPitch = 0.45f;
    private const float FlyerAttackPitch = 1.25f;

    private void Awake()
    {
        audioSource = GetComponent<AudioSource>();
        audioSource.playOnAwake = false;
        audioSource.loop = false;
        audioSource.spatialBlend = 0f;
        audioSourceVolume = ConfigureAudioSource(audioSource, SeaportAudioCategory.Sfx);
    }

    public void PlayPlayerShot()
    {
        if (playerShotClip == null)
        {
            return;
        }

        audioSource.Stop();
        audioSource.clip = playerShotClip;
        audioSource.Play();
    }

    public void PlayPlayerDeath()
    {
        StopPlayerDamage();
        audioSource.Stop();
        PlayOneShot(playerDeathClip);
    }

    public void PlayPlayerDamage()
    {
        if (playerDamageClip == null)
        {
            return;
        }

        if (playerDamageAudioSource == null)
        {
            playerDamageAudioSource = gameObject.AddComponent<AudioSource>();
            playerDamageAudioSource.playOnAwake = false;
            playerDamageAudioSource.loop = false;
            playerDamageAudioSource.spatialBlend = 0f;
            playerDamageAudioSource.volume = audioSourceVolume.BaseVolume;
            playerDamageAudioSource.priority = audioSource.priority;
            playerDamageAudioSource.outputAudioMixerGroup = audioSource.outputAudioMixerGroup;
            ConfigureAudioSource(playerDamageAudioSource, SeaportAudioCategory.Sfx);
        }

        playerDamageAudioSource.Stop();
        playerDamageAudioSource.PlayOneShot(playerDamageClip, 1.2f);
    }

    public void StopPlayerDamage()
    {
        if (playerDamageAudioSource != null)
        {
            playerDamageAudioSource.Stop();
        }
    }

    public void PlayDogAttack()
    {
        PlayOneShot(dogAttackClip);
    }

    public void PlayBossDogAttack()
    {
        if (dogAttackClip == null)
        {
            return;
        }

        if (bossDogAttackAudioSource == null)
        {
            bossDogAttackAudioSource = gameObject.AddComponent<AudioSource>();
            bossDogAttackAudioSource.playOnAwake = false;
            bossDogAttackAudioSource.loop = false;
            bossDogAttackAudioSource.spatialBlend = 0f;
            bossDogAttackAudioSource.volume = audioSourceVolume.BaseVolume;
            bossDogAttackAudioSource.priority = audioSource.priority;
            bossDogAttackAudioSource.outputAudioMixerGroup = audioSource.outputAudioMixerGroup;
            ConfigureAudioSource(bossDogAttackAudioSource, SeaportAudioCategory.Sfx);
        }

        bossDogAttackAudioSource.Stop();
        bossDogAttackAudioSource.clip = dogAttackClip;
        bossDogAttackAudioSource.pitch = BossDogAttackPitch;
        bossDogAttackAudioSource.Play();
    }

    public void PlayFlyerAttackTail()
    {
        if (flyerAttackClip == null)
        {
            return;
        }

        if (flyerAudioSource == null)
        {
            flyerAudioSource = gameObject.AddComponent<AudioSource>();
            flyerAudioSource.playOnAwake = false;
            flyerAudioSource.loop = false;
            flyerAudioSource.spatialBlend = 0f;
            flyerAudioSource.volume = audioSourceVolume.BaseVolume;
            flyerAudioSource.priority = audioSource.priority;
            flyerAudioSource.outputAudioMixerGroup = audioSource.outputAudioMixerGroup;
            ConfigureAudioSource(flyerAudioSource, SeaportAudioCategory.Sfx);
        }

        flyerAudioSource.Stop();
        flyerAudioSource.clip = flyerAttackClip;
        flyerAudioSource.pitch = FlyerAttackPitch;
        flyerAudioSource.time = Mathf.Max(0f, flyerAttackClip.length - flyerAttackTailDuration);
        flyerAudioSource.Play();
    }

    public void StopFlyerAttack()
    {
        if (flyerAudioSource != null && flyerAudioSource.clip == flyerAttackClip)
        {
            flyerAudioSource.Stop();
        }
    }

    public void PlayEnemyDeath()
    {
        audioSource.Stop();
        audioSource.pitch = enemyDeathPitch;
        PlayOneShot(enemyDeathClip);
    }

    public void PlayBossMelee()
    {
        PlayOneShot(bossMeleeClip);
    }

    public void PlayShooterShot()
    {
        PlayProjectileShot(ShooterShotPitch);
    }

    public void PlayBossShot()
    {
        PlayProjectileShot(BossShotPitch);
    }

    public void SetDoorCloseClip(AudioClip clip)
    {
        doorCloseClip = clip;
    }

    public void SetMusicClips(AudioClip mainRoomClip, AudioClip bossRoomClip, AudioClip victoryClip)
    {
        mainRoomMusicClip = mainRoomClip;
        bossRoomMusicClip = bossRoomClip;
        victoryMusicClip = victoryClip;
    }

    public void StartMainRoomMusic()
    {
        if (mainRoomMusicClip == null)
        {
            return;
        }

        EnsureMusicAudioSource();
        StopMusicFade();
        StopVictoryMusicStopRoutine();
        bossMusicStarted = false;
        musicAudioSource.Stop();
        musicAudioSource.clip = mainRoomMusicClip;
        musicAudioSource.loop = true;
        musicAudioSource.ignoreListenerPause = false;
        musicAudioSourceVolume.BaseVolume = MainRoomMusicVolume;
        musicAudioSource.Play();
    }

    public void FadeMainRoomMusicForBossRoom()
    {
        if (bossMusicStarted || musicAudioSource == null || !musicAudioSource.isPlaying ||
            musicAudioSource.clip != mainRoomMusicClip)
        {
            return;
        }

        StopMusicFade();
        musicFadeRoutine = StartCoroutine(FadeMusicVolume(BossRoomTransitionMusicVolume));
    }

    public void RestoreMainRoomMusicVolume()
    {
        if (bossMusicStarted || musicAudioSource == null || !musicAudioSource.isPlaying ||
            musicAudioSource.clip != mainRoomMusicClip)
        {
            return;
        }

        StopMusicFade();
        musicFadeRoutine = StartCoroutine(FadeMusicVolume(MainRoomMusicVolume));
    }

    public void StartBossRoomMusic()
    {
        if (bossMusicStarted || bossRoomMusicClip == null)
        {
            return;
        }

        EnsureMusicAudioSource();
        StopMusicFade();
        StopVictoryMusicStopRoutine();
        bossMusicStarted = true;
        musicAudioSource.Stop();
        musicAudioSource.clip = bossRoomMusicClip;
        musicAudioSource.loop = true;
        musicAudioSource.ignoreListenerPause = false;
        musicAudioSourceVolume.BaseVolume = MainRoomMusicVolume;
        musicAudioSource.Play();
    }

    public void StartVictoryMusic()
    {
        if (victoryMusicClip == null)
        {
            return;
        }

        EnsureMusicAudioSource();
        StopMusicFade();
        StopVictoryMusicStopRoutine();
        bossMusicStarted = true;
        musicAudioSource.Stop();
        musicAudioSource.clip = victoryMusicClip;
        musicAudioSource.loop = false;
        musicAudioSource.ignoreListenerPause = true;
        musicAudioSourceVolume.BaseVolume = MainRoomMusicVolume;
        musicAudioSource.Play();
        victoryMusicStopRoutine = StartCoroutine(StopVictoryMusicAfterDuration(victoryMusicClip));
    }

    public void PlayDoorClose()
    {
        PlayOneShot(doorCloseClip);
    }

    private void PlayOneShot(AudioClip clip)
    {
        if (clip != null)
        {
            audioSource.PlayOneShot(clip);
        }
    }

    private void EnsureMusicAudioSource()
    {
        if (musicAudioSource != null)
        {
            return;
        }

        musicAudioSource = gameObject.AddComponent<AudioSource>();
        musicAudioSource.playOnAwake = false;
        musicAudioSource.loop = true;
        musicAudioSource.spatialBlend = 0f;
        musicAudioSource.priority = 0;
        musicAudioSourceVolume = ConfigureAudioSource(musicAudioSource, SeaportAudioCategory.Music);
    }

    private IEnumerator FadeMusicVolume(float targetVolume)
    {
        var startingVolume = musicAudioSourceVolume.BaseVolume;
        var elapsed = 0f;
        while (elapsed < MusicFadeDuration)
        {
            elapsed += Time.unscaledDeltaTime;
            musicAudioSourceVolume.BaseVolume = Mathf.Lerp(startingVolume, targetVolume,
                Mathf.Clamp01(elapsed / MusicFadeDuration));
            yield return null;
        }

        musicAudioSourceVolume.BaseVolume = targetVolume;
        musicFadeRoutine = null;
    }

    private void StopMusicFade()
    {
        if (musicFadeRoutine == null)
        {
            return;
        }

        StopCoroutine(musicFadeRoutine);
        musicFadeRoutine = null;
    }

    private IEnumerator StopVictoryMusicAfterDuration(AudioClip clip)
    {
        var fadeStart = Mathf.Min(VictoryMusicFadeStart, clip.length);
        yield return new WaitForSecondsRealtime(fadeStart);

        if (musicAudioSource != null && musicAudioSource.clip == clip)
        {
            var fadeDuration = Mathf.Min(VictoryMusicDuration, clip.length) - fadeStart;
            var startingVolume = musicAudioSourceVolume.BaseVolume;
            var elapsed = 0f;

            while (elapsed < fadeDuration && musicAudioSource != null && musicAudioSource.clip == clip)
            {
                elapsed += Time.unscaledDeltaTime;
                musicAudioSourceVolume.BaseVolume = Mathf.Lerp(startingVolume, 0f,
                    Mathf.Clamp01(elapsed / fadeDuration));
                yield return null;
            }

            if (musicAudioSource != null && musicAudioSource.clip == clip)
            {
                musicAudioSourceVolume.BaseVolume = 0f;
                musicAudioSource.Stop();
            }
        }

        victoryMusicStopRoutine = null;
    }

    private void StopVictoryMusicStopRoutine()
    {
        if (victoryMusicStopRoutine == null)
        {
            return;
        }

        StopCoroutine(victoryMusicStopRoutine);
        victoryMusicStopRoutine = null;
    }

    private void PlayProjectileShot(float pitch)
    {
        if (projectileShotClip == null)
        {
            return;
        }

        if (sharedProjectileAudioSource == null)
        {
            var projectileAudioObject = new GameObject("Enemy Projectile Audio");
            DontDestroyOnLoad(projectileAudioObject);
            sharedProjectileAudioSource = projectileAudioObject.AddComponent<AudioSource>();
            sharedProjectileAudioSource.playOnAwake = false;
            sharedProjectileAudioSource.loop = false;
            sharedProjectileAudioSource.spatialBlend = 0f;
            sharedProjectileAudioSourceVolume = ConfigureAudioSource(sharedProjectileAudioSource,
                SeaportAudioCategory.Sfx);
        }

        sharedProjectileAudioSource.Stop();
        sharedProjectileAudioSourceVolume.BaseVolume = audioSourceVolume.BaseVolume;
        sharedProjectileAudioSource.priority = audioSource.priority;
        sharedProjectileAudioSource.outputAudioMixerGroup = audioSource.outputAudioMixerGroup;
        sharedProjectileAudioSource.clip = projectileShotClip;
        sharedProjectileAudioSource.pitch = pitch;
        sharedProjectileAudioSource.Play();
    }

    private static SeaportAudioSourceVolume ConfigureAudioSource(AudioSource source,
        SeaportAudioCategory category)
    {
        var volumeController = source.GetComponent<SeaportAudioSourceVolume>();
        if (volumeController == null)
        {
            volumeController = source.gameObject.AddComponent<SeaportAudioSourceVolume>();
        }

        volumeController.Configure(category);
        return volumeController;
    }
}