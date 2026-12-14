using System.Collections;
using UnityEngine;

[DisallowMultipleComponent]
public class EnemySpriteAnimator : MonoBehaviour
{
    [SerializeField] private SpriteRenderer spriteRenderer;
    [SerializeField] private Transform visualTransform;
    [SerializeField] private bool alignVisualToColliderBottom = true;
    [SerializeField] private Sprite[] idleFrames;
    [SerializeField] private Sprite[] movingFrames;
    [SerializeField] private Sprite[] attackFrames;
    [SerializeField] private Sprite[] hurtFrames;
    [SerializeField] private Sprite[] deathFrames;
    [SerializeField] private bool playHurtAnimation = true;
    [SerializeField, Min(1f)] private float idleFramesPerSecond = 4f;
    [SerializeField, Min(1f)] private float movingFramesPerSecond = 8f;
    [SerializeField, Min(1f)] private float attackFramesPerSecond = 10f;
    [SerializeField, Min(1f)] private float hurtFramesPerSecond = 10f;
    [SerializeField, Min(1f)] private float deathFramesPerSecond = 10f;

    private Health health;
    private SeaportAudio audioPlayer;
    private Rigidbody2D body;
    private BoxCollider2D bodyCollider;
    private Collider2D[] deathColliders;
    private readonly RaycastHit2D[] deathGroundHits = new RaycastHit2D[8];
    private ContactFilter2D groundContactFilter;
    private MotionState motionState = MotionState.Idle;
    private MotionState baseState = MotionState.Idle;
    private float frameTimer;
    private int frameIndex;
    private bool isDead;
    private bool deathAnimationFinished;
    private bool attackLoops;
    private float attackSpeedMultiplier = 1f;
    private Sprite[] currentAttackFrames;

    public bool IsPlayingAttack => motionState == MotionState.Attack;
    public bool IsPlayingHurt => motionState == MotionState.Hurt;
    public event System.Action DeathAnimationFinished;
    public float AttackProgress
    {
        get
        {
            if (!IsPlayingAttack)
            {
                return 1f;
            }

            var frames = GetFrames(MotionState.Attack);
            return frames == null || frames.Length == 0
                ? 1f
                : Mathf.Clamp01((frameIndex + frameTimer * GetFramesPerSecond(MotionState.Attack)) / frames.Length);
        }
    }

    private enum MotionState
    {
        Idle,
        Moving,
        Attack,
        Hurt,
        Death
    }

    private void Awake()
    {
        health = GetComponent<Health>();
        audioPlayer = GetComponent<SeaportAudio>();
        body = GetComponent<Rigidbody2D>();
        bodyCollider = GetComponent<BoxCollider2D>();
        deathColliders = GetComponentsInChildren<Collider2D>();
        groundContactFilter = new ContactFilter2D();
        groundContactFilter.SetLayerMask(~0);
        groundContactFilter.useTriggers = false;
        if (spriteRenderer == null)
        {
            spriteRenderer = GetComponentInChildren<SpriteRenderer>();
        }

        if (visualTransform == null && spriteRenderer != null)
        {
            visualTransform = spriteRenderer.transform;
        }
    }

    private void OnEnable()
    {
        if (health == null)
        {
            health = GetComponent<Health>();
        }

        if (health != null)
        {
            health.Damaged += HandleDamage;
            health.Died += HandleDeath;
        }
    }

    private void OnDisable()
    {
        if (health != null)
        {
            health.Damaged -= HandleDamage;
            health.Died -= HandleDeath;
        }
    }

    private void Start()
    {
        SetState(baseState);
    }

    private void Update()
    {
        var frames = GetFrames(motionState);
        if (frames == null || frames.Length == 0)
        {
            if (motionState == MotionState.Death)
            {
                FinishDeathAnimation();
            }

            return;
        }

        frameTimer += Time.deltaTime;
        var frameDuration = 1f / Mathf.Max(1f, GetFramesPerSecond(motionState));
        while (frameTimer >= frameDuration)
        {
            frameTimer -= frameDuration;
            frameIndex++;
            if (frameIndex >= frames.Length)
            {
                if (IsOneShot(motionState))
                {
                    if (motionState == MotionState.Death)
                    {
                        FinishDeathAnimation();
                        return;
                    }

                    SetState(baseState);
                    return;
                }

                frameIndex = 0;
            }

            ApplyFrame(frames[frameIndex]);
        }
    }

    public void SetMoving(bool moving)
    {
        if (isDead)
        {
            return;
        }

        var targetState = moving ? MotionState.Moving : MotionState.Idle;
        baseState = targetState;
        if (!IsTransient(motionState) && motionState != targetState)
        {
            SetState(targetState);
        }
    }

    public void SetFacingDirection(int direction)
    {
        if (spriteRenderer != null && direction != 0)
        {
            spriteRenderer.flipX = direction < 0;
        }
    }

    public void SetAttackSpeedMultiplier(float multiplier)
    {
        attackSpeedMultiplier = Mathf.Max(0.1f, multiplier);
    }

    public void PlayAttack(bool loop = false)
    {
        PlayAttack(attackFrames, loop);
    }

    public void PlayAttack(Sprite[] frames, bool loop = false)
    {
        if (isDead || motionState == MotionState.Hurt || motionState == MotionState.Death)
        {
            return;
        }

        currentAttackFrames = frames != null && frames.Length > 0 ? frames : attackFrames;
        if (motionState == MotionState.Attack)
        {
            attackLoops = loop;
            return;
        }

        attackLoops = loop;
        SetState(MotionState.Attack);
    }

    public void StopAttack()
    {
        if (motionState == MotionState.Attack)
        {
            attackLoops = false;
            SetState(baseState);
        }
    }

    private void HandleDamage()
    {
        if (!isDead && playHurtAnimation && hurtFrames != null && hurtFrames.Length > 0)
        {
            SetState(MotionState.Hurt);
        }
    }

    private void HandleDeath()
    {
        isDead = true;
        foreach (var behaviour in GetComponents<MonoBehaviour>())
        {
            if (behaviour != this && behaviour != health)
            {
                behaviour.enabled = false;
            }
        }

        foreach (var collider in deathColliders)
        {
            if (collider != null)
            {
                collider.enabled = true;
            }
        }

        if (body != null && !IsGroundedForDeath())
        {
            if (body.bodyType == RigidbodyType2D.Static)
            {
                body.bodyType = RigidbodyType2D.Dynamic;
            }

            body.gravityScale = Mathf.Max(body.gravityScale, 3f);
            body.linearVelocity = new Vector2(0f, body.linearVelocity.y);
            StartCoroutine(WaitForGroundBeforeDeath());
            return;
        }

        BeginDeathAnimation();
    }

    private IEnumerator WaitForGroundBeforeDeath()
    {
        while (!IsGroundedForDeath())
        {
            yield return new WaitForFixedUpdate();
        }

        BeginDeathAnimation();
    }

    private bool IsGroundedForDeath()
    {
        if (bodyCollider == null)
        {
            return true;
        }

        var hitCount = bodyCollider.Cast(Vector2.down, groundContactFilter, deathGroundHits, 0.02f);
        for (var i = 0; i < hitCount; i++)
        {
            var hit = deathGroundHits[i];
            if (hit.collider != null && hit.normal.y > 0.5f && hit.collider.GetComponentInParent<Health>() == null)
            {
                return true;
            }
        }

        return false;
    }

    private void BeginDeathAnimation()
    {
        foreach (var collider in deathColliders)
        {
            if (collider != null)
            {
                collider.enabled = false;
            }
        }

        if (body != null)
        {
            if (body.bodyType != RigidbodyType2D.Static)
            {
                body.linearVelocity = Vector2.zero;
            }

            body.simulated = false;
        }

        audioPlayer?.PlayEnemyDeath();
        SetState(MotionState.Death);
    }

    private void FinishDeathAnimation()
    {
        if (!deathAnimationFinished)
        {
            deathAnimationFinished = true;
            DeathAnimationFinished?.Invoke();
        }

        Destroy(gameObject);
    }

    private void SetState(MotionState state)
    {
        if (state != MotionState.Attack)
        {
            attackLoops = false;
            currentAttackFrames = null;
        }

        motionState = state;
        frameIndex = 0;
        frameTimer = 0f;
        var frames = GetFrames(motionState);
        if (frames != null && frames.Length > 0)
        {
            ApplyFrame(frames[0]);
        }
    }

    private void ApplyFrame(Sprite sprite)
    {
        if (spriteRenderer == null || sprite == null)
        {
            return;
        }

        spriteRenderer.sprite = sprite;
        if (visualTransform != null)
        {
            var center = sprite.bounds.center;
            var bottom = alignVisualToColliderBottom && bodyCollider != null
                ? bodyCollider.offset.y - bodyCollider.size.y * 0.5f - sprite.bounds.min.y
                : -center.y;
            visualTransform.localPosition = new Vector3(-center.x, bottom, 0f);
        }
    }

    private Sprite[] GetFrames(MotionState state)
    {
        switch (state)
        {
            case MotionState.Moving:
                return movingFrames != null && movingFrames.Length > 0 ? movingFrames : idleFrames;
            case MotionState.Attack:
                if (currentAttackFrames != null && currentAttackFrames.Length > 0)
                {
                    return currentAttackFrames;
                }

                return attackFrames != null && attackFrames.Length > 0 ? attackFrames : idleFrames;
            case MotionState.Hurt:
                return hurtFrames != null && hurtFrames.Length > 0 ? hurtFrames : idleFrames;
            case MotionState.Death:
                return deathFrames;
            default:
                return idleFrames;
        }
    }

    private float GetFramesPerSecond(MotionState state)
    {
        switch (state)
        {
            case MotionState.Moving:
                return movingFramesPerSecond;
            case MotionState.Attack:
                return attackFramesPerSecond * attackSpeedMultiplier;
            case MotionState.Hurt:
                return hurtFramesPerSecond;
            case MotionState.Death:
                return deathFramesPerSecond;
            default:
                return idleFramesPerSecond;
        }
    }

    private bool IsOneShot(MotionState state)
    {
        return (state == MotionState.Attack && !attackLoops) || state == MotionState.Hurt ||
               state == MotionState.Death;
    }

    private static bool IsTransient(MotionState state)
    {
        return state == MotionState.Attack || state == MotionState.Hurt || state == MotionState.Death;
    }
}