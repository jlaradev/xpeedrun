using System.Collections;
using UnityEngine;

public class MedkitPickup : MonoBehaviour
{
    private const float PickupSoundDuration = 0.5f;

    private Sprite medicalIcon;
    private AudioClip pickupSound;
    private Sprite whiteSquareSprite;
    private int healingAmount;
    private bool collected;

    public static void Spawn(Vector3 position, Sprite icon, AudioClip sound, int healAmount, bool isBossMedkit)
    {
        var pickupObject = new GameObject("Medkit Pickup");
        pickupObject.transform.position = position + Vector3.up * 0.15f;
        pickupObject.AddComponent<MedkitPickup>().Initialize(icon, sound, healAmount, isBossMedkit);
    }

    private void Awake()
    {
        var body = gameObject.AddComponent<Rigidbody2D>();
        body.mass = 0.5f;
        body.gravityScale = 3f;
        body.constraints = RigidbodyConstraints2D.FreezeRotation;
        body.collisionDetectionMode = CollisionDetectionMode2D.Continuous;

        var collider = gameObject.AddComponent<BoxCollider2D>();
        collider.size = new Vector2(0.5f, 0.38f);
        IgnoreEnemyCollisions(collider);
    }

    private void Initialize(Sprite icon, AudioClip sound, int healAmount, bool isBossMedkit)
    {
        medicalIcon = icon;
        pickupSound = sound;
        healingAmount = Mathf.Max(1, healAmount);
        whiteSquareSprite = Sprite.Create(Texture2D.whiteTexture, new Rect(0f, 0f, 1f, 1f),
            new Vector2(0.5f, 0.5f), 1f);
        var outlineColor = isBossMedkit
            ? new Color(1f, 0.68f, 0.12f, 1f)
            : new Color(0.04f, 0.08f, 0.12f, 1f);
        var caseColor = isBossMedkit ? new Color(0.28f, 0.08f, 0.12f, 1f) : Color.white;
        var accentColor = isBossMedkit
            ? new Color(1f, 0.68f, 0.12f, 1f)
            : new Color(0.8f, 0.12f, 0.18f, 1f);
        CreateBox("Medkit Outline", outlineColor, new Vector2(0.54f, 0.42f),
            Vector2.zero, 2);
        CreateBox("Medkit Case", caseColor, new Vector2(0.5f, 0.38f), Vector2.zero, 3);
        CreateBox("Medkit Handle", accentColor, new Vector2(0.18f, 0.1f),
            new Vector2(0f, 0.2f), 4);
        var iconBackingColor = isBossMedkit ? accentColor : new Color(0.82f, 0.08f, 0.15f, 1f);
        CreateBox("Medical Cross Backing", iconBackingColor, new Vector2(0.24f, 0.24f),
            Vector2.zero, 4);
        if (medicalIcon != null)
        {
            medicalIcon.texture.filterMode = FilterMode.Point;
            var iconObject = new GameObject("Medical Cross");
            iconObject.transform.SetParent(transform, false);
            var iconRenderer = iconObject.AddComponent<SpriteRenderer>();
            iconRenderer.sprite = medicalIcon;
            iconRenderer.sortingOrder = 5;
        }
    }

    private void OnCollisionEnter2D(Collision2D collision)
    {
        IgnoreEnemyCollision(collision.collider);
        IgnoreEnemyCollision(collision.otherCollider);

        if (collected)
        {
            return;
        }

        var player = collision.collider.GetComponentInParent<PlayerDamageReceiver>();
        if (player == null && collision.otherCollider != null)
        {
            player = collision.otherCollider.GetComponentInParent<PlayerDamageReceiver>();
        }

        if (player == null || !player.IsAlive)
        {
            return;
        }

        var playerHealth = player.GetComponent<Health>();
        if (playerHealth == null || !playerHealth.IsAlive || playerHealth.CurrentHealth < 1)
        {
            return;
        }

        collected = true;
        playerHealth.Heal(healingAmount);
        DisablePickup();
        if (pickupSound == null)
        {
            Destroy(gameObject);
            return;
        }

        PlayPickupSound();
        StartCoroutine(DestroyAfterPickupSound());
    }

    private void OnDestroy()
    {
        if (whiteSquareSprite != null)
        {
            Destroy(whiteSquareSprite);
        }
    }

    private void CreateBox(string objectName, Color color, Vector2 size, Vector2 position, int sortingOrder)
    {
        var boxObject = new GameObject(objectName);
        boxObject.transform.SetParent(transform, false);
        boxObject.transform.localPosition = position;
        boxObject.transform.localScale = size;
        var renderer = boxObject.AddComponent<SpriteRenderer>();
        renderer.sprite = whiteSquareSprite;
        renderer.color = color;
        renderer.sortingOrder = sortingOrder;
    }

    private void PlayPickupSound()
    {
        var source = gameObject.AddComponent<AudioSource>();
        source.playOnAwake = false;
        source.loop = false;
        source.spatialBlend = 0f;
        gameObject.AddComponent<SeaportAudioSourceVolume>().Configure(SeaportAudioCategory.Sfx);
        source.PlayOneShot(pickupSound);
    }

    private void IgnoreEnemyCollisions(Collider2D pickupCollider)
    {
        if (pickupCollider == null)
        {
            return;
        }

        foreach (var enemyHealth in FindObjectsByType<Health>())
        {
            if (!IsEnemy(enemyHealth.transform))
            {
                continue;
            }

            foreach (var enemyCollider in enemyHealth.GetComponentsInChildren<Collider2D>())
            {
                if (enemyCollider != pickupCollider)
                {
                    Physics2D.IgnoreCollision(pickupCollider, enemyCollider);
                }
            }
        }
    }

    private void IgnoreEnemyCollision(Collider2D otherCollider)
    {
        if (otherCollider == null || !IsEnemy(otherCollider.transform))
        {
            return;
        }

        var pickupCollider = GetComponent<Collider2D>();
        if (pickupCollider != null && pickupCollider != otherCollider)
        {
            Physics2D.IgnoreCollision(pickupCollider, otherCollider);
        }
    }

    private static bool IsEnemy(Transform target)
    {
        return target.GetComponentInParent<EnemyPatrol>() != null ||
               target.GetComponentInParent<EnemyShooter>() != null ||
               target.GetComponentInParent<EnemyFlyer>() != null ||
               target.GetComponentInParent<SeaportBoss>() != null;
    }

    private void DisablePickup()
    {
        var body = GetComponent<Rigidbody2D>();
        if (body != null)
        {
            body.simulated = false;
        }

        foreach (var collider in GetComponentsInChildren<Collider2D>())
        {
            collider.enabled = false;
        }

        foreach (var renderer in GetComponentsInChildren<SpriteRenderer>())
        {
            renderer.enabled = false;
        }
    }

    private IEnumerator DestroyAfterPickupSound()
    {
        yield return new WaitForSecondsRealtime(PickupSoundDuration);
        Destroy(gameObject);
    }
}