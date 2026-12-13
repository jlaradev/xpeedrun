using System.Collections;
using UnityEngine;

[RequireComponent(typeof(PlayerInputHandler), typeof(PlayerLocomotion))]
public class PlayerWeapon : MonoBehaviour
{
    [SerializeField] private PlayerProjectile projectilePrefab;
    [SerializeField] private float spawnOffset = 0.62f;
    [SerializeField] private Transform muzzle;
    [SerializeField] private Animator muzzleFlashAnimator;
    [SerializeField] private float muzzleFlashDuration = 0.2f;

    private PlayerInputHandler inputHandler;
    private PlayerLocomotion locomotion;
    private SeaportAudio audioPlayer;
    private Coroutine muzzleFlashRoutine;

    private void Awake()
    {
        inputHandler = GetComponent<PlayerInputHandler>();
        locomotion = GetComponent<PlayerLocomotion>();
        audioPlayer = GetComponent<SeaportAudio>();
    }

    private void OnEnable()
    {
        if (inputHandler == null || locomotion == null)
        {
            Debug.LogError("PlayerWeapon requires PlayerInputHandler and PlayerLocomotion.", this);
            enabled = false;
            return;
        }

        if (muzzleFlashAnimator != null)
        {
            muzzleFlashAnimator.gameObject.SetActive(false);
        }

        inputHandler.AttackPressed += Fire;
    }

    private void OnDisable()
    {
        if (inputHandler != null)
        {
            inputHandler.AttackPressed -= Fire;
        }

        if (muzzleFlashRoutine != null)
        {
            StopCoroutine(muzzleFlashRoutine);
            muzzleFlashRoutine = null;
        }

        if (muzzleFlashAnimator != null)
        {
            muzzleFlashAnimator.gameObject.SetActive(false);
        }
    }

    private void Fire()
    {
        if (projectilePrefab == null || locomotion.IsHitStunned)
        {
            return;
        }

        var direction = locomotion.FacingDirection;
        var spawnPosition = muzzle != null
            ? muzzle.position
            : transform.position + Vector3.right * (direction * spawnOffset);
        var projectile = Instantiate(projectilePrefab, spawnPosition, Quaternion.identity);
        projectile.Initialize(direction, transform);
        audioPlayer?.PlayPlayerShot();
        PlayMuzzleFlash();
    }

    private void PlayMuzzleFlash()
    {
        if (muzzleFlashAnimator == null)
        {
            return;
        }

        if (muzzleFlashRoutine != null)
        {
            StopCoroutine(muzzleFlashRoutine);
        }

        muzzleFlashAnimator.gameObject.SetActive(true);
        muzzleFlashAnimator.Play("MuzzleFlash", 0, 0f);
        muzzleFlashRoutine = StartCoroutine(HideMuzzleFlash());
    }

    private IEnumerator HideMuzzleFlash()
    {
        yield return new WaitForSeconds(muzzleFlashDuration);
        muzzleFlashAnimator.gameObject.SetActive(false);
        muzzleFlashRoutine = null;
    }
}