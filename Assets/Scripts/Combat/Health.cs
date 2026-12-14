using System;
using System.Collections;
using UnityEngine;

public class Health : MonoBehaviour
{
    [SerializeField] private int maxHealth = 3;
    [SerializeField] private bool destroyOnDeath = true;
    [SerializeField] private Color hitColor = new Color(1f, 0.2f, 0.2f);
    [SerializeField] private float hitFlashDuration = 0.12f;
    [SerializeField] private bool tintOnDeath = true;

    private SpriteRenderer[] spriteRenderers;
    private Color[] originalColors;
    private Coroutine hitFeedback;
    private Color persistentTint = Color.white;
    private bool hitFeedbackActive;
    private float damageRemainder;
    private float damageMultiplier = 1f;

    public int CurrentHealth { get; private set; }
    public int MaxHealth => maxHealth;
    public bool IsAlive { get; private set; } = true;
    public event Action Damaged;
    public event Action Healed;
    public event Action Died;

    private void Awake()
    {
        CurrentHealth = Mathf.Max(1, maxHealth);
        spriteRenderers = GetComponentsInChildren<SpriteRenderer>();
        originalColors = new Color[spriteRenderers.Length];
        for (var i = 0; i < spriteRenderers.Length; i++)
        {
            originalColors[i] = spriteRenderers[i].color;
        }
    }

    public bool TakeDamage(int amount)
    {
        if (!IsAlive || amount <= 0)
        {
            return false;
        }

        var totalDamage = amount * damageMultiplier + damageRemainder;
        var appliedDamage = Mathf.FloorToInt(totalDamage);
        damageRemainder = totalDamage - appliedDamage;
        if (appliedDamage <= 0)
        {
            return false;
        }

        CurrentHealth = Mathf.Max(0, CurrentHealth - appliedDamage);
        if (CurrentHealth == 0)
        {
            IsAlive = false;
            StopHitFeedback();
            persistentTint = Color.white;
            if (tintOnDeath)
            {
                SetSpriteColor(hitColor);
            }
            else
            {
                RestoreSpriteColors();
            }

            foreach (var collider in GetComponentsInChildren<Collider2D>())
            {
                collider.enabled = false;
            }

            Died?.Invoke();
            if (destroyOnDeath)
            {
                Destroy(gameObject);
            }

            return true;
        }

        Damaged?.Invoke();
        if (hitFlashDuration > 0f && spriteRenderers.Length > 0)
        {
            StopHitFeedback();
            hitFeedback = StartCoroutine(ShowHitFeedback());
        }

        return true;
    }

    public bool Heal(int amount)
    {
        if (!IsAlive || amount <= 0 || CurrentHealth >= maxHealth)
        {
            return false;
        }

        CurrentHealth = Mathf.Min(maxHealth, CurrentHealth + amount);
        Healed?.Invoke();
        return true;
    }

    public void SetDamageMultiplier(float multiplier)
    {
        damageMultiplier = Mathf.Clamp01(multiplier);
    }

    public void SetPersistentTint(Color tint)
    {
        persistentTint = tint;
        if (!hitFeedbackActive)
        {
            RestoreSpriteColors();
        }
    }

    private IEnumerator ShowHitFeedback()
    {
        hitFeedbackActive = true;
        SetSpriteColor(hitColor);
        yield return new WaitForSeconds(hitFlashDuration);
        hitFeedback = null;
        hitFeedbackActive = false;
        RestoreSpriteColors();
    }

    private void StopHitFeedback()
    {
        if (hitFeedback == null)
        {
            return;
        }

        StopCoroutine(hitFeedback);
        hitFeedback = null;
        hitFeedbackActive = false;
    }

    private void SetSpriteColor(Color color)
    {
        foreach (var spriteRenderer in spriteRenderers)
        {
            spriteRenderer.color = color;
        }
    }

    private void RestoreSpriteColors()
    {
        for (var i = 0; i < spriteRenderers.Length; i++)
        {
            if (spriteRenderers[i] != null)
            {
                spriteRenderers[i].color = originalColors[i] * persistentTint;
            }
        }
    }
}