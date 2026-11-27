using UnityEngine;
using UnityEngine.InputSystem;

public class PlayerController : MonoBehaviour
{
    [SerializeField] private float walkSpeed = 4f;
    [SerializeField] private float crouchSpeed = 2f;
    [SerializeField] private Key crouchKey = Key.LeftShift;

    private Rigidbody2D body;
    private Vector2 moveDirection;

    public bool IsCrouching { get; private set; }
    public bool IsMoving { get; private set; }

    private void Awake()
    {
        body = GetComponent<Rigidbody2D>();
    }

    private void Update()
    {
        Keyboard keyboard = Keyboard.current;
        if (keyboard == null)
        {
            moveDirection = Vector2.zero;
            IsMoving = false;
            return;
        }

        moveDirection = Vector2.zero;

        if (keyboard.wKey.isPressed || keyboard.upArrowKey.isPressed)
        {
            moveDirection.y += 1f;
        }

        if (keyboard.sKey.isPressed || keyboard.downArrowKey.isPressed)
        {
            moveDirection.y -= 1f;
        }

        if (keyboard.aKey.isPressed || keyboard.leftArrowKey.isPressed)
        {
            moveDirection.x -= 1f;
        }

        if (keyboard.dKey.isPressed || keyboard.rightArrowKey.isPressed)
        {
            moveDirection.x += 1f;
        }

        moveDirection = moveDirection.normalized;
        IsCrouching = keyboard[crouchKey].isPressed || keyboard.rightShiftKey.isPressed;
        IsMoving = moveDirection.sqrMagnitude > 0f;
    }

    private void FixedUpdate()
    {
        float currentSpeed = IsCrouching ? crouchSpeed : walkSpeed;
        body.MovePosition(body.position + moveDirection * currentSpeed * Time.fixedDeltaTime);
    }

    public void Setup(float newWalkSpeed, float newCrouchSpeed)
    {
        walkSpeed = newWalkSpeed;
        crouchSpeed = newCrouchSpeed;
    }

    public void ResetPosition(Vector2 position)
    {
        body.position = position;
        transform.position = position;
        moveDirection = Vector2.zero;
        IsCrouching = false;
        IsMoving = false;
    }
}
