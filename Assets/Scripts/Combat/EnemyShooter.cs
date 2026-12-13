using UnityEngine;

public class EnemyShooter : MonoBehaviour
{
    [SerializeField] private EnemyProjectile projectilePrefab;
    [SerializeField] private float shotInterval = 2.5f;
    [SerializeField] private float projectileSpeed = 6f;
    [SerializeField] private Vector2 muzzleOffset = new Vector2(-0.55f, 0f);
    [SerializeField] private float lineOfSightRetryInterval = 0.15f;

    private PlayerDamageReceiver player;
    private Health health;
    private EnemySpriteAnimator spriteAnimator;
    private SeaportAudio audioPlayer;
    private float nextShotTime;

    private void Start()
    {
        player = FindAnyObjectByType<PlayerDamageReceiver>();
        health = GetComponent<Health>();
        spriteAnimator = GetComponent<EnemySpriteAnimator>();
        audioPlayer = GetComponent<SeaportAudio>();
        spriteAnimator?.SetMoving(false);
        nextShotTime = Time.time + Mathf.Max(0f, shotInterval);
    }

    private void Update()
    {
        if (player == null || !player.isActiveAndEnabled || !player.IsAlive ||
            (health != null && !health.IsAlive))
        {
            return;
        }

        var horizontalOffset = player.transform.position.x - transform.position.x;
        spriteAnimator?.SetFacingDirection(horizontalOffset < 0f ? -1 : 1);
        if (projectilePrefab == null || Time.time < nextShotTime)
        {
            return;
        }

        if (!HasLineOfSight())
        {
            nextShotTime = Time.time + Mathf.Max(0.05f, lineOfSightRetryInterval);
            return;
        }

        FireAtPlayer();
        nextShotTime = Time.time + Mathf.Max(0.1f, shotInterval);
    }

    private bool HasLineOfSight()
    {
        var origin = GetMuzzlePosition();
        var target = (Vector2)player.transform.position;
        var direction = target - origin;
        var distance = direction.magnitude;
        if (distance <= Mathf.Epsilon)
        {
            return true;
        }

        var hits = Physics2D.RaycastAll(origin, direction / distance, distance);
        foreach (var hit in hits)
        {
            var hitCollider = hit.collider;
            if (hitCollider == null || hitCollider.isTrigger ||
                hitCollider.transform == transform || hitCollider.transform.IsChildOf(transform))
            {
                continue;
            }

            if (hitCollider.GetComponentInParent<Health>() != null &&
                hitCollider.GetComponentInParent<PlayerDamageReceiver>() == null)
            {
                continue;
            }

            return hitCollider.GetComponentInParent<PlayerDamageReceiver>() == player;
        }

        return false;
    }

    private void FireAtPlayer()
    {
        var spawnPosition = GetMuzzlePosition();
        var direction = (Vector2)player.transform.position - spawnPosition;
        var projectile = Instantiate(projectilePrefab, spawnPosition, Quaternion.identity);
        projectile.Initialize(direction, transform, projectileSpeed);
        audioPlayer?.PlayShooterShot();
        spriteAnimator?.PlayAttack();
    }

    private Vector2 GetMuzzlePosition()
    {
        var direction = player != null && player.transform.position.x < transform.position.x ? -1f : 1f;
        return (Vector2)transform.position + new Vector2(Mathf.Abs(muzzleOffset.x) * direction, muzzleOffset.y);
    }
}