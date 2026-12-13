using UnityEngine;

[RequireComponent(typeof(Rigidbody2D), typeof(BoxCollider2D))]
public class EnemyPatrol : MonoBehaviour
{
    public const float DefaultBodyMass = 50f;

    [SerializeField] private float speed = 2f;
    [SerializeField] private int initialDirection = 1;
    [SerializeField] private EnemyProjectile rageProjectilePrefab;
    [SerializeField] private float rageProjectileSpeed = 6f;
    [SerializeField] private float rageVolleyInterval = 1.5f;
    [SerializeField] private float rageMovementSpeedMultiplier = 1.5f;
    [SerializeField] private Color rageTint = new Color(1f, 0.65f, 0.4f, 1f);

    private static readonly Vector2[] RageVolleyDirections =
    {
        Vector2.up,
        Vector2.left,
        Vector2.right,
        new Vector2(-1f, 1f).normalized,
        new Vector2(1f, 1f).normalized
    };

    private Rigidbody2D body;
    private BoxCollider2D bodyCollider;
    private EnemySpriteAnimator spriteAnimator;
    private Health health;
    private SeaportAudio audioPlayer;
    private int direction;
    private bool movementActive = true;
    private bool rivalBossDefeated;
    private float nextRageVolleyTime;

    public bool IsMovementActive => movementActive;

    private void Awake()
    {
        body = GetComponent<Rigidbody2D>();
        bodyCollider = GetComponent<BoxCollider2D>();
        spriteAnimator = GetComponent<EnemySpriteAnimator>();
        health = GetComponent<Health>();
        audioPlayer = GetComponent<SeaportAudio>();
        direction = initialDirection < 0 ? -1 : 1;
    }

    private void Start()
    {
        foreach (var enemy in FindObjectsByType<EnemyContactDamage>())
        {
            IgnoreCollisionsWith(enemy);
        }

        foreach (var boss in FindObjectsByType<SeaportBoss>())
        {
            IgnoreCollisionsWith(boss);
        }
    }

    private void FixedUpdate()
    {
        if (!movementActive)
        {
            var stoppedVelocity = body.linearVelocity;
            stoppedVelocity.x = 0f;
            body.linearVelocity = stoppedVelocity;
            spriteAnimator?.SetMoving(false);
            return;
        }

        if (bodyCollider != null && !HasGroundAhead())
        {
            direction *= -1;
        }

        var velocity = body.linearVelocity;
        velocity.x = direction * speed * (rivalBossDefeated ? rageMovementSpeedMultiplier : 1f);
        body.linearVelocity = velocity;
        if (spriteAnimator == null || !spriteAnimator.IsPlayingAttack)
        {
            spriteAnimator?.SetFacingDirection(direction);
        }

        spriteAnimator?.SetMoving(true);
    }

    private void Update()
    {
        if (!rivalBossDefeated || !movementActive || (health != null && !health.IsAlive) ||
            rageProjectilePrefab == null || Time.time < nextRageVolleyTime)
        {
            return;
        }

        FireRageVolley();
        nextRageVolleyTime = Time.time + Mathf.Max(0.1f, rageVolleyInterval);
    }

    public void SetMovementActive(bool active)
    {
        movementActive = active;
        if (!active && body != null)
        {
            var velocity = body.linearVelocity;
            velocity.x = 0f;
            body.linearVelocity = velocity;
        }

        spriteAnimator?.SetMoving(active);
    }

    public void PlayAttackSound()
    {
        if (rageProjectilePrefab != null)
        {
            audioPlayer?.PlayBossDogAttack();
            return;
        }

        audioPlayer?.PlayDogAttack();
    }

    public void SetInitialDirection(int value)
    {
        initialDirection = value < 0 ? -1 : 1;
        direction = initialDirection;
    }

    public void EnrageAfterBossDefeated()
    {
        if (rivalBossDefeated || (health != null && !health.IsAlive))
        {
            return;
        }

        rivalBossDefeated = true;
        nextRageVolleyTime = Time.time;
        health?.SetPersistentTint(rageTint);
    }

    private void FireRageVolley()
    {
        var spawnPosition = body.position + Vector2.up * 0.3f;
        audioPlayer?.PlayBossShot();
        foreach (var projectileDirection in RageVolleyDirections)
        {
            var projectile = Instantiate(rageProjectilePrefab, spawnPosition, Quaternion.identity);
            projectile.Initialize(projectileDirection, transform, rageProjectileSpeed, true);
        }
    }

    private bool HasGroundAhead()
    {
        var bounds = bodyCollider.bounds;
        var origin = new Vector2(bounds.center.x + direction * (bounds.extents.x + 0.05f),
            bounds.min.y + 0.05f);
        var hits = Physics2D.RaycastAll(origin, Vector2.down, 0.3f);
        foreach (var hit in hits)
        {
            if (hit.collider != null && hit.collider.attachedRigidbody != body && !hit.collider.isTrigger &&
                hit.collider.GetComponentInParent<Health>() == null)
            {
                return true;
            }
        }

        return false;
    }

    private void OnCollisionEnter2D(Collision2D collision)
    {
        HandleCollision(collision);
    }

    private void OnCollisionStay2D(Collision2D collision)
    {
        HandleCollision(collision);
    }

    private void HandleCollision(Collision2D collision)
    {
        var otherCollider = collision.collider;
        if (otherCollider != null && otherCollider.attachedRigidbody == body)
        {
            otherCollider = collision.otherCollider;
        }

        if (otherCollider == null || otherCollider.GetComponentInParent<Health>() != null)
        {
            return;
        }

        for (var i = 0; i < collision.contactCount; i++)
        {
            var contact = collision.GetContact(i);
            if (Mathf.Abs(contact.normal.x) > 0.5f)
            {
                direction = contact.point.x > body.position.x ? -1 : 1;
                return;
            }
        }
    }

    private void IgnoreCollisionsWith(Component enemy)
    {
        if (enemy == null || enemy.transform == transform)
        {
            return;
        }

        var patrolColliders = GetComponentsInChildren<Collider2D>();
        var enemyColliders = enemy.GetComponentsInChildren<Collider2D>();
        foreach (var patrolCollider in patrolColliders)
        {
            if (patrolCollider == null || !patrolCollider.enabled)
            {
                continue;
            }

            foreach (var enemyCollider in enemyColliders)
            {
                if (enemyCollider == null || !enemyCollider.enabled ||
                    patrolCollider.attachedRigidbody == enemyCollider.attachedRigidbody)
                {
                    continue;
                }

                Physics2D.IgnoreCollision(patrolCollider, enemyCollider, true);
            }
        }
    }
}