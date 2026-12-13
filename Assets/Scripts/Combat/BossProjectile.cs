using UnityEngine;

[RequireComponent(typeof(Rigidbody2D), typeof(CircleCollider2D))]
public class BossProjectile : MonoBehaviour
{
    [SerializeField] private int damage = 2;
    [SerializeField] private float lifetime = 10f;

    private Rigidbody2D body;
    private Transform owner;

    private void Awake()
    {
        body = GetComponent<Rigidbody2D>();
        var renderer = GetComponentInChildren<SpriteRenderer>();
        if (renderer != null)
        {
            renderer.color = Color.red;
        }
    }

    public void Initialize(Vector2 direction, Transform ownerTransform, float speed)
    {
        owner = ownerTransform;
        if (direction.sqrMagnitude <= Mathf.Epsilon)
        {
            direction = Vector2.right;
        }

        body.linearVelocity = direction.normalized * speed;
        transform.right = direction.normalized;
        Destroy(gameObject, lifetime);
    }

    private void OnTriggerEnter2D(Collider2D other)
    {
        if (other.GetComponentInParent<PlayerProjectile>() != null)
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
            return;
        }

        player.TakeDamage(damage, body.linearVelocity.normalized);
        Destroy(gameObject);
    }
}