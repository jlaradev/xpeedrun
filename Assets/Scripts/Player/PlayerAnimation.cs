using System;
using System.Collections;
using UnityEngine;

[RequireComponent(typeof(Animator), typeof(PlayerLocomotion), typeof(PlayerInputHandler))]
[RequireComponent(typeof(Health))]
[RequireComponent(typeof(PlayerDamageReceiver))]
public class PlayerAnimation : MonoBehaviour
{
    private static readonly int IdleState = Animator.StringToHash("Idle");
    private static readonly int WalkState = Animator.StringToHash("Walk");
    private static readonly int RunState = Animator.StringToHash("Run");
    private static readonly int JumpState = Animator.StringToHash("Jump");
    private static readonly int HitState = Animator.StringToHash("Hit");
    private static readonly int DeathState = Animator.StringToHash("Death");

    private Animator animator;
    private PlayerLocomotion locomotion;
    private PlayerInputHandler inputHandler;
    private Health health;
    private PlayerDamageReceiver damageReceiver;
    private SeaportAudio audioPlayer;
    private Coroutine damageAudioStopRoutine;
    private int currentState;

    public event Action DeathAnimationFinished;

    private void Awake()
    {
        animator = GetComponent<Animator>();
        locomotion = GetComponent<PlayerLocomotion>();
        inputHandler = GetComponent<PlayerInputHandler>();
        health = GetComponent<Health>();
        damageReceiver = GetComponent<PlayerDamageReceiver>();
        audioPlayer = GetComponent<SeaportAudio>();
    }

    private void Update()
    {
        var nextState = GetAnimationState();
        if (currentState == HitState && (nextState != HitState ||
            animator.GetCurrentAnimatorStateInfo(0).normalizedTime >= 1f) && damageAudioStopRoutine == null)
        {
            damageAudioStopRoutine = StartCoroutine(StopPlayerDamageAfterTail());
        }

        if (nextState == currentState)
        {
            return;
        }

        currentState = nextState;
        if (currentState == DeathState)
        {
            HideWeaponVisuals();
            audioPlayer?.PlayPlayerDeath();
        }

        animator.Play(currentState, 0, 0f);
        if (currentState == DeathState)
        {
            StartCoroutine(WaitForDeathAnimation());
        }
    }

    private IEnumerator WaitForDeathAnimation()
    {
        yield return null;
        while (animator != null)
        {
            var state = animator.GetCurrentAnimatorStateInfo(0);
            if (state.shortNameHash == DeathState && state.normalizedTime >= 1f)
            {
                break;
            }

            yield return null;
        }

        if (health != null && !health.IsAlive)
        {
            DeathAnimationFinished?.Invoke();
        }
    }

    private IEnumerator StopPlayerDamageAfterTail()
    {
        yield return new WaitForSeconds(0.2f);
        audioPlayer?.StopPlayerDamage();
        damageAudioStopRoutine = null;
    }

    private void HideWeaponVisuals()
    {
        SetVisualActive("Visuals/Arm", false);
        SetVisualActive("Visuals/Hand", false);
        SetVisualActive("Visuals/Gun", false);
        SetVisualActive("Visuals/Muzzle", false);
    }

    private void SetVisualActive(string path, bool isActive)
    {
        var visual = transform.Find(path);
        if (visual != null && visual.gameObject.activeSelf != isActive)
        {
            visual.gameObject.SetActive(isActive);
        }
    }

    private int GetAnimationState()
    {
        if (!health.IsAlive && damageReceiver.IsDeathAnimationReady)
        {
            return DeathState;
        }

        if (damageReceiver.IsDeathRecoilActive || locomotion.IsHitStunned)
        {
            return HitState;
        }

        if (!locomotion.IsGrounded)
        {
            return JumpState;
        }

        if (locomotion.IsDashing || Mathf.Abs(inputHandler.MoveInput.x) >= 0.8f)
        {
            return RunState;
        }

        return Mathf.Abs(inputHandler.MoveInput.x) > 0.05f ? WalkState : IdleState;
    }
}