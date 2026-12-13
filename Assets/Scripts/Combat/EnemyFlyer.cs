using UnityEngine;

[RequireComponent(typeof(Rigidbody2D), typeof(BoxCollider2D))]
public class EnemyFlyer : MonoBehaviour
{
    [SerializeField] private float detectionRange = 10f;
    [SerializeField] private float followSpeed = 2.2f;
    [SerializeField] private Vector2 approachOffset = new Vector2(0.65f, 2.4f);
    [SerializeField] private float approachTolerance = 0.3f;
    [SerializeField] private float attackSpeed = 5.5f;
    [SerializeField] private float attackTargetBelowPlayer = 1.5f;
    [SerializeField] private float attackCooldown = 1.8f;
    [SerializeField] private float maxAttackDuration = 4f;
    [SerializeField] private float hoverAmplitude = 0.08f;
    [SerializeField] private float hoverFrequency = 2f;

    private Rigidbody2D body;
    private PlayerDamageReceiver player;
    private Health health;
    private EnemySpriteAnimator spriteAnimator;
    private SeaportAudio audioPlayer;
    private Vector2 hoverPosition;
    private Vector2 attackDirection;
    private float attackStartedAt;
    private float nextAttackAt;
    private float approachSide = 1f;
    private bool attackSoundPlayed;
    private FlightState state;

    private enum FlightState
    {
        Dormant,
        Approach,
        Diving
    }

    private void Awake()
    {
        body = GetComponent<Rigidbody2D>();
        health = GetComponent<Health>();
        spriteAnimator = GetComponent<EnemySpriteAnimator>();
        audioPlayer = GetComponent<SeaportAudio>();
    }

    private void Start()
    {
        player = FindAnyObjectByType<PlayerDamageReceiver>();
        IgnoreCollisionsWithEnemies();
        hoverPosition = body.position;
        body.gravityScale = 0f;
        spriteAnimator?.SetMoving(false);
    }

    private void IgnoreCollisionsWithEnemies()
    {
        var enemyHealths = FindObjectsByType<Health>();
        var flyerColliders = GetComponentsInChildren<Collider2D>();
        foreach (var enemyHealth in enemyHealths)
        {
            if (enemyHealth == null || enemyHealth.transform == transform ||
                enemyHealth.GetComponentInParent<PlayerDamageReceiver>() != null)
            {
                continue;
            }

            var enemyColliders = enemyHealth.GetComponentsInChildren<Collider2D>();
            foreach (var flyerCollider in flyerColliders)
            {
                if (flyerCollider == null || !flyerCollider.isActiveAndEnabled)
                {
                    continue;
                }

                foreach (var enemyCollider in enemyColliders)
                {
                    if (enemyCollider == null || !enemyCollider.isActiveAndEnabled ||
                        flyerCollider.attachedRigidbody == enemyCollider.attachedRigidbody)
                    {
                        continue;
                    }

                    Physics2D.IgnoreCollision(flyerCollider, enemyCollider, true);
                }
            }
        }
    }

    private void Update()
    {
        if (health != null && !health.IsAlive)
        {
            return;
        }

        if (state == FlightState.Diving)
        {
            if (!attackSoundPlayed && spriteAnimator != null && spriteAnimator.AttackProgress >= 0.2f)
            {
                attackSoundPlayed = true;
                audioPlayer?.PlayFlyerAttackTail();
            }

            if (Time.time - attackStartedAt >= Mathf.Max(0.5f, maxAttackDuration))
            {
                FinishAttack();
            }

            return;
        }

        if (player == null || !player.isActiveAndEnabled || !player.IsAlive)
        {
            return;
        }

        if (state == FlightState.Dormant)
        {
            if (!HasLineOfSight())
            {
                return;
            }

            approachSide = body.position.x < player.transform.position.x ? -1f : 1f;
            state = FlightState.Approach;
        }

        if (state == FlightState.Approach && Time.time >= nextAttackAt &&
            Vector2.Distance(body.position, GetApproachTarget()) <= Mathf.Max(0.05f, approachTolerance))
        {
            BeginAttack();
        }
    }

    private void FixedUpdate()
    {
        if (state == FlightState.Diving)
        {
            body.linearVelocity = attackDirection * attackSpeed;
            return;
        }

        if (state == FlightState.Approach && player != null && player.isActiveAndEnabled && player.IsAlive)
        {
            var approachTarget = GetApproachTarget();
            var offset = approachTarget - body.position;
            body.linearVelocity = Vector2.zero;
            body.MovePosition(Vector2.MoveTowards(body.position, approachTarget,
                Mathf.Max(0f, followSpeed) * Time.fixedDeltaTime));
            if (Mathf.Abs(offset.x) > 0.01f)
            {
                spriteAnimator?.SetFacingDirection(offset.x < 0f ? -1 : 1);
            }

            spriteAnimator?.SetMoving(offset.sqrMagnitude > 0.01f);
            return;
        }

        body.linearVelocity = Vector2.zero;
        var hoverOffset = Mathf.Sin(Time.time * hoverFrequency) * hoverAmplitude;
        body.MovePosition(hoverPosition + Vector2.up * hoverOffset);
    }

    private bool HasLineOfSight()
    {
        var origin = (Vector2)transform.position;
        var target = (Vector2)player.transform.position;
        var offset = target - origin;
        var distance = offset.magnitude;
        if (distance > detectionRange || distance <= Mathf.Epsilon)
        {
            return false;
        }

        var hits = Physics2D.RaycastAll(origin, offset / distance, distance);
        var nearestHitDistance = float.MaxValue;
        Collider2D nearestCollider = null;
        foreach (var hit in hits)
        {
            var hitCollider = hit.collider;
            if (hitCollider == null || hitCollider.isTrigger || hitCollider.transform == transform ||
                hitCollider.transform.IsChildOf(transform))
            {
                continue;
            }

            if (hitCollider.GetComponentInParent<Health>() != null &&
                hitCollider.GetComponentInParent<PlayerDamageReceiver>() == null)
            {
                continue;
            }

            if (hit.distance < nearestHitDistance)
            {
                nearestHitDistance = hit.distance;
                nearestCollider = hitCollider;
            }
        }

        return nearestCollider != null && nearestCollider.GetComponentInParent<PlayerDamageReceiver>() == player;
    }

    private Vector2 GetApproachTarget()
    {
        return (Vector2)player.transform.position + new Vector2(approachSide * Mathf.Abs(approachOffset.x),
            Mathf.Abs(approachOffset.y));
    }

    private void BeginAttack()
    {
        var target = (Vector2)player.transform.position + Vector2.down * Mathf.Max(0.1f, attackTargetBelowPlayer);
        var offset = target - body.position;
        attackDirection = new Vector2(offset.x, -Mathf.Max(0.5f, Mathf.Abs(offset.y))).normalized;
        state = FlightState.Diving;
        attackStartedAt = Time.time;
        attackSoundPlayed = false;
        spriteAnimator?.SetMoving(false);
        spriteAnimator?.SetFacingDirection(attackDirection.x < 0f ? -1 : 1);
        spriteAnimator?.PlayAttack(true);
        body.linearVelocity = attackDirection * attackSpeed;
    }

    private void FinishAttack()
    {
        state = FlightState.Approach;
        audioPlayer?.StopFlyerAttack();
        body.linearVelocity = Vector2.zero;
        hoverPosition = body.position;
        nextAttackAt = Time.time + Mathf.Max(0.1f, attackCooldown);
        if (player != null)
        {
            approachSide = body.position.x < player.transform.position.x ? -1f : 1f;
        }

        spriteAnimator?.StopAttack();
        spriteAnimator?.SetMoving(false);
    }

    private void OnCollisionEnter2D(Collision2D collision)
    {
        if (state != FlightState.Diving || FindPlayer(collision) != null)
        {
            return;
        }

        var hitGround = false;
        var hitWall = false;
        for (var i = 0; i < collision.contactCount; i++)
        {
            var normal = collision.GetContact(i).normal;
            hitGround |= Mathf.Abs(normal.y) > 0.5f && attackDirection.y < 0f;
            hitWall |= Mathf.Abs(normal.x) > 0.5f;
        }

        if (hitGround)
        {
            FinishAttack();
        }
        else if (hitWall)
        {
            attackDirection = Vector2.down;
        }
    }

    private static PlayerDamageReceiver FindPlayer(Collision2D collision)
    {
        var player = collision.collider.GetComponentInParent<PlayerDamageReceiver>();
        if (player == null && collision.otherCollider != null)
        {
            player = collision.otherCollider.GetComponentInParent<PlayerDamageReceiver>();
        }

        return player;
    }
}