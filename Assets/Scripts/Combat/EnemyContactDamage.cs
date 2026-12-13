using UnityEngine;

public class EnemyContactDamage : MonoBehaviour
{
    [SerializeField] private int damage = 1;
    [SerializeField] private bool attackOnProximity;
    [SerializeField] private float attackProximity = 1.8f;
    [SerializeField] private float attackAnimationCooldown = 1f;

    private EnemySpriteAnimator spriteAnimator;
    private PlayerDamageReceiver player;
    private Health health;
    private float nextAttackTime;

    private void Awake()
    {
        spriteAnimator = GetComponent<EnemySpriteAnimator>();
        health = GetComponent<Health>();
    }

    private void Start()
    {
        player = FindAnyObjectByType<PlayerDamageReceiver>();
    }

    private void Update()
    {
        if (!attackOnProximity || spriteAnimator == null || player == null || !player.isActiveAndEnabled ||
            !player.IsAlive || (health != null && !health.IsAlive) || Time.time < nextAttackTime)
        {
            return;
        }

        var offset = (Vector2)player.transform.position - (Vector2)transform.position;
        if (offset.sqrMagnitude > attackProximity * attackProximity)
        {
            return;
        }

        spriteAnimator.SetFacingDirection(offset.x < 0f ? -1 : 1);
        spriteAnimator.PlayAttack();
        nextAttackTime = Time.time + Mathf.Max(0.1f, attackAnimationCooldown);
    }

    private void OnCollisionStay2D(Collision2D collision)
    {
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