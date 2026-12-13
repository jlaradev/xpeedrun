using UnityEngine;

[RequireComponent(typeof(Rigidbody2D), typeof(BoxCollider2D), typeof(Health))]
public class SeaportBoss : MonoBehaviour
{
    [SerializeField] private EnemySpriteAnimator spriteAnimator;
    [SerializeField] private BossProjectile projectilePrefab;
    [SerializeField] private Sprite[] attack3Frames;
    [SerializeField] private Sprite[] attack4Frames;
    [SerializeField] private Sprite[] specialFrames;
    [SerializeField] private float moveSpeed = 2f;
    [SerializeField] private float preferredRange = 2f;
    [SerializeField] private float detectionRange = 24f;
    [SerializeField] private float attackCooldown = 0.65f;
    [SerializeField] private float projectileSpeed = 5f;
    [SerializeField] private float shieldHealthThreshold = 0.5f;
    [SerializeField] private float buffAttackSpeedMultiplier = 1.6f;
    [SerializeField] private float buffMovementSpeedMultiplier = 1.6f;
    [SerializeField] private float guardDeathAttackSpeedMultiplier = 2f;
    [SerializeField] private float guardDeathProjectileSpeedMultiplier = 1.5f;
    [SerializeField] private Color shieldTint = new Color(0.25f, 0.65f, 1f, 1f);

    private Rigidbody2D body;
    private Health health;
    private PlayerDamageReceiver player;
    private SeaportAudio audioPlayer;
    private Action activeAction;
    private int facingDirection = 1;
    private bool attackEffectApplied;
    private float attackHitProgress;
    private float nextAttackTime;
    private bool shieldGlowActive;
    private bool guardDefeated;
    private bool hasDetectedPlayer;
    private bool encounterActivated;
    private Vector2 projectileTargetPosition;
    private readonly RaycastHit2D[] sightHits = new RaycastHit2D[16];

    public event System.Action PlayerDetected;

    private enum Action
    {
        None,
        Melee,
        Projectile,
        Shield
    }

    private void Awake()
    {
        body = GetComponent<Rigidbody2D>();
        health = GetComponent<Health>();
        audioPlayer = GetComponent<SeaportAudio>();
        if (spriteAnimator == null)
        {
            spriteAnimator = GetComponent<EnemySpriteAnimator>();
        }
    }

    private void Start()
    {
        player = FindAnyObjectByType<PlayerDamageReceiver>();
        spriteAnimator?.SetMoving(false);
    }

    private void Update()
    {
        if (health == null || !health.IsAlive)
        {
            return;
        }

        if (!encounterActivated)
        {
            spriteAnimator?.SetMoving(false);
            return;
        }

        if (activeAction != Action.None)
        {
            UpdateActiveAction();
            return;
        }

        if (player == null || !player.isActiveAndEnabled || !player.IsAlive)
        {
            spriteAnimator?.SetMoving(false);
            return;
        }

        if (!hasDetectedPlayer)
        {
            if (!CanSeePlayer())
            {
                spriteAnimator?.SetMoving(false);
                return;
            }

            MarkPlayerDetected();
        }

        var offset = (Vector2)player.transform.position - body.position;
        if (Mathf.Abs(offset.x) > 0.05f)
        {
            facingDirection = offset.x < 0f ? -1 : 1;
            spriteAnimator?.SetFacingDirection(facingDirection);
        }

        if (health.CurrentHealth <= health.MaxHealth * shieldHealthThreshold && !shieldGlowActive &&
            activeAction != Action.Shield)
        {
            BeginShield();
            return;
        }

        if (Time.time < nextAttackTime)
        {
            return;
        }

        var horizontalDistance = Mathf.Abs(offset.x);
        if (horizontalDistance <= 1.5f && Mathf.Abs(offset.y) <= 2f)
        {
            BeginAttack(Action.Melee, attack3Frames, 0.62f);
        }
        else
        {
            BeginAttack(Action.Projectile, attack4Frames, 0.52f);
        }
    }

    public void ActivateEncounter()
    {
        encounterActivated = true;
        if (player != null && player.isActiveAndEnabled && player.IsAlive)
        {
            MarkPlayerDetected();
        }
    }

    private void MarkPlayerDetected()
    {
        if (hasDetectedPlayer)
        {
            return;
        }

        hasDetectedPlayer = true;
        PlayerDetected?.Invoke();
    }

    public void NotifyGuardDefeated()
    {
        if (guardDefeated)
        {
            return;
        }

        guardDefeated = true;
        UpdateAttackCadence();
    }

    private void FixedUpdate()
    {
        if (body == null || health == null || !health.IsAlive || activeAction != Action.None ||
            player == null || !player.isActiveAndEnabled || !player.IsAlive || !hasDetectedPlayer)
        {
            if (body != null && (activeAction != Action.None || player == null || !player.isActiveAndEnabled ||
                                 !player.IsAlive || !hasDetectedPlayer))
            {
                body.linearVelocity = new Vector2(0f, body.linearVelocity.y);
            }

            return;
        }

        var horizontalOffset = player.transform.position.x - body.position.x;
        var distance = Mathf.Abs(horizontalOffset);
        var direction = horizontalOffset < 0f ? -1f : 1f;
        var movement = 0f;
        if (distance > preferredRange + 0.15f)
        {
            movement = direction;
        }
        else if (distance < preferredRange - 0.75f)
        {
            movement = -direction * 0.65f;
        }

        var movementSpeed = moveSpeed * (shieldGlowActive ? buffMovementSpeedMultiplier : 1f);
        body.linearVelocity = new Vector2(movement * movementSpeed, body.linearVelocity.y);
        spriteAnimator?.SetMoving(Mathf.Abs(movement) > 0.01f);
    }

    private void UpdateActiveAction()
    {
        if (activeAction == Action.Shield)
        {
            if (!shieldGlowActive && (spriteAnimator == null || !spriteAnimator.IsPlayingAttack))
            {
                shieldGlowActive = true;
                health.SetPersistentTint(shieldTint);
                UpdateAttackCadence();
                FinishAction(false);
            }

            return;
        }

        if (spriteAnimator != null && !spriteAnimator.IsPlayingAttack)
        {
            FinishAction();
            return;
        }

        if (!attackEffectApplied && spriteAnimator != null && spriteAnimator.AttackProgress >= attackHitProgress)
        {
            attackEffectApplied = true;
            ApplyAttackEffect();
        }

    }

    private void BeginAttack(Action action, Sprite[] frames, float hitProgress)
    {
        activeAction = action;
        attackEffectApplied = false;
        attackHitProgress = hitProgress;
        if (action == Action.Projectile && player != null)
        {
            projectileTargetPosition = player.transform.position;
        }

        if (action == Action.Melee)
        {
            audioPlayer?.PlayBossMelee();
        }

        body.linearVelocity = new Vector2(0f, body.linearVelocity.y);
        spriteAnimator?.SetMoving(false);
        spriteAnimator?.PlayAttack(frames);
        if (spriteAnimator == null)
        {
            attackEffectApplied = true;
            ApplyAttackEffect();
            FinishAction();
        }
    }

    private void BeginShield()
    {
        activeAction = Action.Shield;
        shieldGlowActive = false;
        body.linearVelocity = new Vector2(0f, body.linearVelocity.y);
        health.SetDamageMultiplier(0.5f);
        UpdateAttackCadence();
        spriteAnimator?.SetMoving(false);
        spriteAnimator?.PlayAttack(specialFrames);
    }

    private void ApplyAttackEffect()
    {
        switch (activeAction)
        {
            case Action.Melee:
                DamageInFront(1, new Vector2(1.45f, 1.05f));
                break;
            case Action.Projectile:
                FireProjectile();
                break;
        }
    }

    private void DamageInFront(int damage, Vector2 size)
    {
        var center = body.position + new Vector2(facingDirection * size.x * 0.5f, 0.3f);
        var hits = Physics2D.OverlapBoxAll(center, size, 0f);
        foreach (var hit in hits)
        {
            var target = hit.GetComponentInParent<PlayerDamageReceiver>();
            if (target == null)
            {
                continue;
            }

            target.TakeDamage(damage, new Vector2(facingDirection, 0.25f));
            break;
        }
    }

    private void FireProjectile()
    {
        if (projectilePrefab == null)
        {
            return;
        }

        var spawnPosition = body.position + new Vector2(facingDirection * 0.55f, 0.25f);
        var direction = projectileTargetPosition - spawnPosition;
        var projectile = Instantiate(projectilePrefab, spawnPosition, Quaternion.identity);
        var speedMultiplier = guardDefeated ? guardDeathProjectileSpeedMultiplier : 1f;
        projectile.Initialize(direction, transform, projectileSpeed * speedMultiplier);
        audioPlayer?.PlayBossShot();
    }

    private void FinishAction(bool applyAttackCooldown = true)
    {
        activeAction = Action.None;
        var cooldown = attackCooldown / GetAttackCadenceMultiplier();
        nextAttackTime = Time.time + (applyAttackCooldown ? cooldown : 0f);
    }

    private float GetAttackCadenceMultiplier()
    {
        var multiplier = shieldGlowActive ? buffAttackSpeedMultiplier : 1f;
        return multiplier * (guardDefeated ? guardDeathAttackSpeedMultiplier : 1f);
    }

    private void UpdateAttackCadence()
    {
        spriteAnimator?.SetAttackSpeedMultiplier(GetAttackCadenceMultiplier());
    }

    private bool CanSeePlayer()
    {
        if (body == null || player == null || !player.isActiveAndEnabled || !player.IsAlive)
        {
            return false;
        }

        var origin = body.position + Vector2.up * 0.3f;
        var offset = (Vector2)player.transform.position + Vector2.up * 0.3f - origin;
        var distance = offset.magnitude;
        if (distance > detectionRange)
        {
            return false;
        }

        if (distance <= Mathf.Epsilon)
        {
            return true;
        }

        var filter = new ContactFilter2D();
        filter.SetLayerMask(Physics2D.DefaultRaycastLayers);
        filter.useTriggers = false;
        var hitCount = Physics2D.Raycast(origin, offset / distance, filter, sightHits, distance);
        var closestDistance = float.PositiveInfinity;
        Collider2D closestCollider = null;
        for (var i = 0; i < hitCount; i++)
        {
            var hit = sightHits[i];
            var hitCollider = hit.collider;
            if (hitCollider == null || hitCollider.isTrigger || hitCollider.transform == transform ||
                hitCollider.transform.IsChildOf(transform) || hit.distance >= closestDistance)
            {
                continue;
            }

            closestDistance = hit.distance;
            closestCollider = hitCollider;
        }

        return closestCollider != null && closestCollider.GetComponentInParent<PlayerDamageReceiver>() == player;
    }

    private void OnCollisionEnter2D(Collision2D collision)
    {
        DamagePlayerOnContact(collision.collider, collision.otherCollider);
    }

    private void OnCollisionStay2D(Collision2D collision)
    {
        DamagePlayerOnContact(collision.collider, collision.otherCollider);
    }

    private void OnTriggerEnter2D(Collider2D other)
    {
        DamagePlayerOnContact(other);
    }

    private void OnTriggerStay2D(Collider2D other)
    {
        DamagePlayerOnContact(other);
    }

    private void DamagePlayerOnContact(Collider2D firstCollider, Collider2D secondCollider = null)
    {
        var target = firstCollider != null ? firstCollider.GetComponentInParent<PlayerDamageReceiver>() : null;
        if (target == null && secondCollider != null)
        {
            target = secondCollider.GetComponentInParent<PlayerDamageReceiver>();
        }

        if (target == null || !target.IsAlive || health == null || !health.IsAlive)
        {
            return;
        }

        var direction = ((Vector2)target.transform.position - body.position).normalized;
        target.TakeDamage(1, direction);
    }

    private void OnDisable()
    {
        health?.SetPersistentTint(Color.white);
        health?.SetDamageMultiplier(1f);
        spriteAnimator?.SetAttackSpeedMultiplier(1f);
        shieldGlowActive = false;
    }
}