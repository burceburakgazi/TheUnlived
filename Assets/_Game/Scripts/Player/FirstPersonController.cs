using UnityEngine;
using UnityEngine.InputSystem;

[RequireComponent(typeof(CharacterController))]
public class FirstPersonController : MonoBehaviour
{
    [Header("Movement Settings")]
    [SerializeField, Min(0)] private float moveSpeed = 4f;
    [SerializeField] private float gravity = -9.81f;
    [SerializeField, Min(0)] private float sprintSpeed = 7f;
    [SerializeField, Min(0)] private float jumpHeight = 1.05f;

    private CharacterController controller;
    private float verticalVelocity;
    private void Awake() => controller = GetComponent<CharacterController>();
    private void OnDisable() => verticalVelocity = 0;

    private void Update()
    {
        float dt = Time.deltaTime;
        if (!controller || !controller.enabled || dt <= 0) return;
        var kb = Keyboard.current;
        Vector3 direction = Vector3.zero;
        float speed = moveSpeed;
        float g = -Mathf.Max(.1f, Mathf.Abs(gravity));
        bool grounded = controller.isGrounded && verticalVelocity <= 0;
        if (grounded) verticalVelocity = -2f;
        if (kb != null && Cursor.lockState == CursorLockMode.Locked)
        {
            int x = (kb.dKey.isPressed ? 1 : 0) - (kb.aKey.isPressed ? 1 : 0);
            int z = (kb.wKey.isPressed ? 1 : 0) - (kb.sKey.isPressed ? 1 : 0);
            direction = Vector3.ProjectOnPlane(transform.right*x + transform.forward*z, Vector3.up).normalized;
            if (kb.leftShiftKey.isPressed || kb.rightShiftKey.isPressed)
                speed = Mathf.Max(moveSpeed,sprintSpeed);
            if (grounded && kb.spaceKey.wasPressedThisFrame && jumpHeight > 0)
                verticalVelocity = Mathf.Sqrt(-2f*g*jumpHeight);
        }
        Vector3 delta = direction*(speed*dt);
        delta.y = (verticalVelocity + .5f*g*dt)*dt;
        verticalVelocity += g*dt;
        var flags = controller.Move(delta);
        if ((flags & CollisionFlags.Above)!=0 && verticalVelocity>0) verticalVelocity=0;
        if ((flags & CollisionFlags.Below)!=0 && verticalVelocity<0) verticalVelocity=-2f;
    }
}
