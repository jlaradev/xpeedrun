using System;
using System.Collections;
using UnityEngine;

[RequireComponent(typeof(Health), typeof(Rigidbody2D))]
public class PlayerDamageReceiver : MonoBehaviour
{
    [SerializeField] private float invulnerabilityDuration = 0.9f;
    [SerializeField] private float horizontalKnockbackSpeed = 4.5f;
    [SerializeField] private float verticalKnockbackSpeed = 3.2f;
    [SerializeField] private float hitStunDuration = 0.28f;

    private Health health;
    private Rigidbody2D body;
    private PlayerInputHandler inputHandler;
    private PlayerLocomotion locomotion;
    private PlayerWeapon weapon;
    private Coroutine deathRecoilRoutine;
    private float nextDamageTime;

    public bool IsAlive => health != null && health.IsAlive;
    public bool IsDeathRecoilActive { get; private set; }
    public bool IsDeathAnimationReady { get; private set; }
    public event Action DeathAnimationReady;

    private void Awake()
    {
        health = GetComponent<Health>();
        body = GetComponent<Rigidbody2D>();
        inputHandler = GetComponent<PlayerInputHandler>();
        locomotion = GetComponent<PlayerLocomotion>();
        weapon = GetComponent<PlayerWeapon>();
        health.Died += OnDeath;
    }

    private void OnDestroy()
    {
        if (health != null)
        {
            health.Died -= OnDeath;
        }
    }

    public bool TakeDamage(int amount)
    {
        return TakeDamage(amount, Vector2.zero);
    }

    public bool TakeDamage(int amount, Vector2 knockbackDirection)
    {
        if (health == null || !health.IsAlive || Time.time < nextDamageTime)
        {
            return false;
        }

        IsDeathRecoilActive = amount > 0 && amount >= health.CurrentHealth;
        if (!health.TakeDamage(amount))
        {
            IsDeathRecoilActive = false;
            return false;
        }

        nextDamageTime = Time.time + Mathf.Max(0f, invulnerabilityDuration);
        if ((health.IsAlive || IsDeathRecoilActive) && locomotion != null)
        {
            var horizontalDirection = Mathf.Abs(knockbackDirection.x) > 0.01f
                ? Mathf.Sign(knockbackDirection.x)
                : -locomotion.FacingDirection;
            var knockbackVelocity = new Vector2(horizontalDirection * horizontalKnockbackSpeed,
                verticalKnockbackSpeed);
            locomotion.ApplyHitStun(knockbackVelocity, hitStunDuration, IsDeathRecoilActive);
        }

        return true;
    }

    private void OnDeath()
    {
        if (inputHandler != null)
        {
            inputHandler.enabled = false;
        }

        if (weapon != null)
        {
            weapon.enabled = false;
        }

        foreach (var playerCollider in GetComponentsInChildren<Collider2D>())
        {
            if (playerCollider != null)
            {
                playerCollider.enabled = true;
            }
        }

        deathRecoilRoutine = StartCoroutine(FinishDeathSequence(IsDeathRecoilActive));
    }

    private IEnumerator FinishDeathSequence(bool waitForFinalRecoil)
    {
        if (waitForFinalRecoil)
        {
            yield return new WaitForSeconds(Mathf.Max(0f, hitStunDuration));
        }

        IsDeathRecoilActive = false;
        locomotion?.PrepareForDeathLanding();
        while (locomotion != null && !locomotion.IsGroundedNow)
        {
            yield return new WaitForFixedUpdate();
        }

        StopLocomotionAndPhysics();
        IsDeathAnimationReady = true;
        DeathAnimationReady?.Invoke();
        deathRecoilRoutine = null;
    }

    private void StopLocomotionAndPhysics()
    {
        if (locomotion != null)
        {
            locomotion.enabled = false;
        }

        body.linearVelocity = Vector2.zero;
        body.simulated = false;
        foreach (var collider in GetComponentsInChildren<Collider2D>())
        {
            collider.enabled = false;
        }
    }
}