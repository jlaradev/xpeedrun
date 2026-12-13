using UnityEngine;

[RequireComponent(typeof(Rigidbody2D), typeof(BoxCollider2D))]
public class EnemyProjectile : MonoBehaviour
{
    [SerializeField] private int damage = 1;
    [SerializeField] private float lifetime = 4f;

    private Rigidbody2D body;
    private Transform owner;

    private void Awake()
    {
        body = GetComponent<Rigidbody2D>();
    }

    public void Initialize(Vector2 direction, Transform ownerTransform, float speed)
    {
        owner = ownerTransform;
        body.linearVelocity = direction.normalized * speed;
        if (direction.sqrMagnitude > Mathf.Epsilon)
        {
            transform.right = direction.normalized;
        }

        Destroy(gameObject, lifetime);
    }

    private void OnTriggerEnter2D(Collider2D other)
    {
        if (owner != null && (other.transform == owner || other.transform.IsChildOf(owner)))
        {
            return;
        }

        var player = other.GetComponentInParent<PlayerDamageReceiver>();
        if (player != null)
        {
            player.TakeDamage(damage, body.linearVelocity.normalized);
        }

        Destroy(gameObject);
    }
}