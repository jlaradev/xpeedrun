using UnityEngine;

[RequireComponent(typeof(Health))]
public class MedkitDrop : MonoBehaviour
{
    [SerializeField, Range(0f, 1f)] private float dropChance = 0.1f;
    [SerializeField] private Sprite medkitSprite;
    [SerializeField] private Sprite bossMedkitSprite;
    [SerializeField] private AudioClip pickupSound;

    private Health health;
    private Health rivalBossHealth;
    private bool isBossDrop;
    private bool hasDropped;

    private void Awake()
    {
        health = GetComponent<Health>();
    }

    private void OnEnable()
    {
        if (health == null)
        {
            health = GetComponent<Health>();
        }

        if (health != null)
        {
            health.Died += HandleOwnerDied;
        }
    }

    private void OnDisable()
    {
        if (health != null)
        {
            health.Died -= HandleOwnerDied;
        }
    }

    public void Configure(Sprite icon, AudioClip sound, float chance)
    {
        medkitSprite = icon;
        pickupSound = sound;
        dropChance = Mathf.Clamp01(chance);
    }

    public void ConfigureBossDrop(Health rivalHealth)
    {
        isBossDrop = true;
        rivalBossHealth = rivalHealth;
    }

    private void HandleOwnerDied()
    {
        if (hasDropped)
        {
            return;
        }

        hasDropped = true;
        var shouldDrop = isBossDrop
            ? rivalBossHealth != null && rivalBossHealth.IsAlive
            : Random.value < dropChance;
        if (shouldDrop)
        {
            MedkitPickup.Spawn(transform.position, isBossDrop ? bossMedkitSprite : medkitSprite, pickupSound,
                isBossDrop ? 2 : 1, isBossDrop);
        }
    }
}