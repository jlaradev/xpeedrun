using UnityEngine;

[RequireComponent(typeof(Rigidbody2D), typeof(BoxCollider2D))]
public class EnemyPatrol : MonoBehaviour
{
    public const float DefaultBodyMass = 50f;

    [SerializeField] private float speed = 2f;
    [SerializeField] private int initialDirection = 1;

    private Rigidbody2D body;
    private EnemySpriteAnimator spriteAnimator;
    private int direction;

    private void Awake()
    {
        body = GetComponent<Rigidbody2D>();
        spriteAnimator = GetComponent<EnemySpriteAnimator>();
        direction = initialDirection < 0 ? -1 : 1;
    }

    private void FixedUpdate()
    {
        var velocity = body.linearVelocity;
        velocity.x = direction * speed;
        body.linearVelocity = velocity;
        spriteAnimator?.SetFacingDirection(direction);
        spriteAnimator?.SetMoving(true);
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
}