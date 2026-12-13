using UnityEngine;

[RequireComponent(typeof(Rigidbody2D), typeof(BoxCollider2D))]
public class PlayerProjectile : MonoBehaviour
{
    [SerializeField] private float speed = 16f;
    [SerializeField] private float lifetime = 2f;

    private Rigidbody2D body;
    private Transform owner;

    private void Awake()
    {
        body = GetComponent<Rigidbody2D>();
        var renderer = GetComponent<SpriteRenderer>();
        if (renderer != null)
        {
            renderer.color = Color.green;
        }
    }

    public void Initialize(int direction, Transform ownerTransform)
    {
        var horizontalDirection = direction < 0 ? -1 : 1;
        owner = ownerTransform;
        body.linearVelocity = new Vector2(horizontalDirection * speed, 0f);
        Destroy(gameObject, lifetime);
    }

    private void OnTriggerEnter2D(Collider2D other)
    {
        if (other.GetComponentInParent<BossProjectile>() != null ||
            other.GetComponentInParent<EnemyProjectile>() != null)
        {
            return;
        }

        if (owner != null && (other.transform == owner || other.transform.IsChildOf(owner)))
        {
            return;
        }

        var targetHealth = other.GetComponent<Health>();
        if (targetHealth == null)
        {
            targetHealth = other.GetComponentInParent<Health>();
        }

        if (targetHealth != null)
        {
            targetHealth.TakeDamage(1);
        }

        Destroy(gameObject);
    }
}