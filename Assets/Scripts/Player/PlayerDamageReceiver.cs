using System;
using System.Collections;
using System.Collections.Generic;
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
    private SeaportAudio audioPlayer;
    private Coroutine deathRecoilRoutine;
    private Coroutine enemyCollisionIgnoreRoutine;
    private readonly List<ColliderPair> ignoredEnemyCollisions = new List<ColliderPair>();
    private float nextDamageTime;

    private struct ColliderPair
    {
        public Collider2D playerCollider;
        public Collider2D enemyCollider;
    }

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
        audioPlayer = GetComponent<SeaportAudio>();
        health.Died += OnDeath;
    }

    private void OnDestroy()
    {
        StopEnemyCollisionIgnore();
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

        audioPlayer?.PlayPlayerDamage();

        var invulnerabilityTime = Mathf.Max(0f, invulnerabilityDuration);
        nextDamageTime = Time.time + invulnerabilityTime;
        if (health.IsAlive && invulnerabilityTime > 0f)
        {
            BeginEnemyCollisionIgnore(invulnerabilityTime);
        }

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

    private void BeginEnemyCollisionIgnore(float duration)
    {
        StopEnemyCollisionIgnore();
        IgnoreCollisionsWithEnemies(FindObjectsByType<EnemyContactDamage>());
        IgnoreCollisionsWithEnemies(FindObjectsByType<SeaportBoss>());
        enemyCollisionIgnoreRoutine = StartCoroutine(RestoreEnemyCollisionsAfter(duration));
    }

    private void IgnoreCollisionsWithEnemies<T>(T[] enemies) where T : Component
    {
        var playerColliders = GetComponentsInChildren<Collider2D>();
        foreach (var enemy in enemies)
        {
            if (enemy == null || enemy.gameObject == gameObject)
            {
                continue;
            }

            var enemyColliders = enemy.GetComponentsInChildren<Collider2D>();
            foreach (var playerCollider in playerColliders)
            {
                if (playerCollider == null || !playerCollider.isActiveAndEnabled)
                {
                    continue;
                }

                foreach (var enemyCollider in enemyColliders)
                {
                    if (enemyCollider == null || !enemyCollider.isActiveAndEnabled ||
                        Physics2D.GetIgnoreCollision(playerCollider, enemyCollider))
                    {
                        continue;
                    }

                    Physics2D.IgnoreCollision(playerCollider, enemyCollider, true);
                    ignoredEnemyCollisions.Add(new ColliderPair
                    {
                        playerCollider = playerCollider,
                        enemyCollider = enemyCollider
                    });
                }
            }
        }
    }

    private IEnumerator RestoreEnemyCollisionsAfter(float duration)
    {
        yield return new WaitForSeconds(duration);
        RestoreEnemyCollisionPairs();
        enemyCollisionIgnoreRoutine = null;
    }

    private void StopEnemyCollisionIgnore()
    {
        if (enemyCollisionIgnoreRoutine != null)
        {
            StopCoroutine(enemyCollisionIgnoreRoutine);
            enemyCollisionIgnoreRoutine = null;
        }

        RestoreEnemyCollisionPairs();
    }

    private void RestoreEnemyCollisionPairs()
    {
        foreach (var pair in ignoredEnemyCollisions)
        {
            if (pair.playerCollider != null && pair.enemyCollider != null)
            {
                Physics2D.IgnoreCollision(pair.playerCollider, pair.enemyCollider, false);
            }
        }

        ignoredEnemyCollisions.Clear();
    }

    private void OnDeath()
    {
        StopEnemyCollisionIgnore();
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