
using UnityEngine;
using UnityEngine.InputSystem;

[RequireComponent(typeof(CharacterController))]
public class FirstPersonController : MonoBehaviour
{
    [Header("Movement Settings")]
    [SerializeField] private float moveSpeed = 4f;
    [SerializeField] private float gravity = -9.81f;

    private CharacterController controller;
    private float verticalVelocity;

    private void Awake()
    {
        controller = GetComponent<CharacterController>();
    }

    private void Update()
    {
        HandleMovement();
    }

    private void HandleMovement()
    {
        Keyboard keyboard = Keyboard.current;

        float horizontal = 0f;
        float vertical = 0f;

        if (keyboard != null &&
            Cursor.lockState == CursorLockMode.Locked)
        {
            if (keyboard.aKey.isPressed)
                horizontal -= 1f;

            if (keyboard.dKey.isPressed)
                horizontal += 1f;

            if (keyboard.wKey.isPressed)
                vertical += 1f;

            if (keyboard.sKey.isPressed)
                vertical -= 1f;
        }

        Vector3 direction =
            transform.right * horizontal +
            transform.forward * vertical;

        direction = direction.normalized;

        if (controller.isGrounded && verticalVelocity < 0f)
        {
            verticalVelocity = -2f;
        }

        verticalVelocity += gravity * Time.deltaTime;

        Vector3 velocity = direction * moveSpeed;
        velocity.y = verticalVelocity;

        controller.Move(velocity * Time.deltaTime);
    }
}
