using System.Collections;
using UnityEngine;

[RequireComponent(typeof(SpriteRenderer), typeof(BoxCollider2D))]
public class TargetDummy : MonoBehaviour
{
    [SerializeField] private Color hitColor = new Color(1f, 0.2f, 0.2f);
    [SerializeField] private float hitFlashDuration = 0.2f;

    private SpriteRenderer spriteRenderer;
    private Color originalColor;
    private Coroutine hitFeedback;

    public int HitCount { get; private set; }

    private void Awake()
    {
        spriteRenderer = GetComponent<SpriteRenderer>();
        originalColor = spriteRenderer.color;
    }

    public void RegisterHit()
    {
        HitCount++;
        if (hitFeedback != null)
        {
            StopCoroutine(hitFeedback);
        }

        hitFeedback = StartCoroutine(ShowHitFeedback());
    }

    private IEnumerator ShowHitFeedback()
    {
        spriteRenderer.color = hitColor;
        yield return new WaitForSeconds(hitFlashDuration);
        spriteRenderer.color = originalColor;
        hitFeedback = null;
    }
}