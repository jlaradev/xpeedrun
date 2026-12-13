using UnityEngine;

public class EnemyContactDamage : MonoBehaviour
{
    private const float AttackImpactProgress = 0.5f;

    [SerializeField] private int damage = 1;
    [SerializeField] private bool attackOnProximity;
    [SerializeField] private float attackProximity = 1.8f;
    [SerializeField] private float attackAnimationCooldown = 1f;

    private EnemySpriteAnimator spriteAnimator;
    private EnemyPatrol patrol;
    private PlayerDamageReceiver player;
    private Health health;
    private SeaportAudio audioPlayer;
    private float nextAttackTime;
    private int attackDirection = 1;
    private bool attackHitResolved;

    private void Awake()
    {
        spriteAnimator = GetComponent<EnemySpriteAnimator>();
        patrol = GetComponent<EnemyPatrol>();
        health = GetComponent<Health>();
        audioPlayer = GetComponent<SeaportAudio>();
    }

    private void Start()
    {
        player = FindAnyObjectByType<PlayerDamageReceiver>();
    }

    private void Update()
    {
        if (!attackOnProximity || spriteAnimator == null || player == null || !player.isActiveAndEnabled ||
            !player.IsAlive || (health != null && !health.IsAlive) ||
            (patrol != null && !patrol.IsMovementActive))
        {
            return;
        }

        if (spriteAnimator.IsPlayingAttack)
        {
            if (!attackHitResolved && spriteAnimator.AttackProgress >= AttackImpactProgress)
            {
                ApplyProximityAttack();
                attackHitResolved = true;
            }

            return;
        }

        if (Time.time < nextAttackTime)
        {
            return;
        }

        var offset = (Vector2)player.transform.position - (Vector2)transform.position;
        if (offset.sqrMagnitude > attackProximity * attackProximity)
        {
            return;
        }

        attackDirection = offset.x < 0f ? -1 : 1;
        attackHitResolved = false;
        spriteAnimator.SetFacingDirection(attackDirection);
        if (patrol != null)
        {
            patrol.PlayAttackSound();
        }
        else
        {
            audioPlayer?.PlayDogAttack();
        }
        spriteAnimator.PlayAttack();
        nextAttackTime = Time.time + Mathf.Max(0.1f, attackAnimationCooldown);
    }

    private void ApplyProximityAttack()
    {
        if (player == null || !player.isActiveAndEnabled || !player.IsAlive)
        {
            return;
        }

        var offset = (Vector2)player.transform.position - (Vector2)transform.position;
        if (offset.sqrMagnitude > attackProximity * attackProximity || offset.x * attackDirection <= 0f)
        {
            return;
        }

        player.TakeDamage(damage, offset.normalized);
    }

    private void OnCollisionStay2D(Collision2D collision)
    {
        if (patrol != null && !patrol.IsMovementActive)
        {
            return;
        }

        var player = FindPlayer(collision);

        if (player != null)
        {
            var knockbackDirection = (player.transform.position - transform.position).normalized;
            player.TakeDamage(damage, knockbackDirection);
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