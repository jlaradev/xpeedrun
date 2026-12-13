using UnityEngine;

[RequireComponent(typeof(Rigidbody2D), typeof(BoxCollider2D))]
public class EnemyProjectile : MonoBehaviour
{
    [SerializeField] private int damage = 1;
    [SerializeField] private float lifetime = 4f;

    private Rigidbody2D body;
    private Transform owner;
    private bool ignoreNonPlayerCollisions;

    private void Awake()
    {
        body = GetComponent<Rigidbody2D>();
        var renderer = GetComponentInChildren<SpriteRenderer>();
        if (renderer != null)
        {
            renderer.color = Color.red;
        }
    }

    public void Initialize(Vector2 direction, Transform ownerTransform, float speed,
        bool ignoreNonPlayerCollisions = false)
    {
        owner = ownerTransform;
        this.ignoreNonPlayerCollisions = ignoreNonPlayerCollisions;
        body.linearVelocity = direction.normalized * speed;
        if (direction.sqrMagnitude > Mathf.Epsilon)
        {
            transform.right = direction.normalized;
        }

        Destroy(gameObject, lifetime);
    }

    private void OnTriggerEnter2D(Collider2D other)
    {
        if (other.GetComponentInParent<PlayerProjectile>() != null ||
            other.GetComponentInParent<EnemyProjectile>() != null)
        {
            return;
        }

        if (owner != null && (other.transform == owner || other.transform.IsChildOf(owner)))
        {
            return;
        }

        var player = other.GetComponentInParent<PlayerDamageReceiver>();
        if (player == null)
        {
            if (!ignoreNonPlayerCollisions)
            {
                Destroy(gameObject);
            }

            return;
        }

        player.TakeDamage(damage, body.linearVelocity.normalized);
        Destroy(gameObject);
    }
}