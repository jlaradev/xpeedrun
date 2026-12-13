using System;
using UnityEngine;
using UnityEngine.InputSystem;

public class PlayerInputHandler : MonoBehaviour
{
    [SerializeField] private InputActionAsset inputActions;
    [SerializeField] private float doubleTapWindow = 0.25f;

    private InputActionMap playerMap;
    private InputAction moveAction;
    private InputAction jumpAction;
    private InputAction dashAction;
    private InputAction attackAction;
    private int lastTappedDirection;
    private float lastTapTime;

    public event Action<Vector2> MoveChanged;
    public event Action JumpPressed;
    public event Action DashPressed;
    public event Action AttackPressed;

    public Vector2 MoveInput { get; private set; }

    private void OnEnable()
    {
        if (inputActions == null)
        {
            Debug.LogError("PlayerInputHandler requires an InputActionAsset.", this);
            enabled = false;
            return;
        }

        playerMap = inputActions.FindActionMap("Player", true);
        moveAction = playerMap.FindAction("Move", true);
        jumpAction = playerMap.FindAction("Jump", true);
        dashAction = playerMap.FindAction("Dash", true);
        attackAction = playerMap.FindAction("Attack", true);

        moveAction.performed += OnMove;
        moveAction.canceled += OnMove;
        jumpAction.performed += OnJump;
        dashAction.performed += OnDash;
        attackAction.performed += OnAttack;
        playerMap.Enable();
        MoveInput = moveAction.ReadValue<Vector2>();
    }

    private void OnDisable()
    {
        MoveInput = Vector2.zero;
        lastTappedDirection = 0;
        lastTapTime = 0f;
        if (playerMap == null)
        {
            return;
        }

        moveAction.performed -= OnMove;
        moveAction.canceled -= OnMove;
        jumpAction.performed -= OnJump;
        dashAction.performed -= OnDash;
        attackAction.performed -= OnAttack;
        playerMap.Disable();
    }

    private void OnMove(InputAction.CallbackContext context)
    {
        var previousDirection = GetHorizontalDirection(MoveInput.x);
        MoveInput = context.ReadValue<Vector2>();
        MoveChanged?.Invoke(MoveInput);

        var currentDirection = GetHorizontalDirection(MoveInput.x);
        if (currentDirection != 0 && currentDirection != previousDirection)
        {
            RegisterDirectionalTap(currentDirection);
        }
    }

    private static int GetHorizontalDirection(float horizontal)
    {
        if (horizontal > 0.5f)
        {
            return 1;
        }

        return horizontal < -0.5f ? -1 : 0;
    }

    private void RegisterDirectionalTap(int direction)
    {
        var currentTime = Time.unscaledTime;
        if (direction == lastTappedDirection &&
            currentTime - lastTapTime <= Mathf.Max(0f, doubleTapWindow))
        {
            lastTappedDirection = 0;
            lastTapTime = 0f;
            DashPressed?.Invoke();
            return;
        }

        lastTappedDirection = direction;
        lastTapTime = currentTime;
    }

    private void OnJump(InputAction.CallbackContext context)
    {
        JumpPressed?.Invoke();
    }

    private void OnDash(InputAction.CallbackContext context)
    {
        DashPressed?.Invoke();
    }

    private void OnAttack(InputAction.CallbackContext context)
    {
        AttackPressed?.Invoke();
    }
}