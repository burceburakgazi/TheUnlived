using System;
using UnityEngine;
using UnityEngine.InputSystem;

// Lives on the player. Holds at most one token and throws it with the left mouse button.
[RequireComponent(typeof(CharacterController))]
public sealed class TokenThrower : MonoBehaviour
{
    public event Action<bool> HeldChanged;

    ThrowableSettings settings;
    ThrowableToken held;
    MouseLook look;

    public void Setup(ThrowableSettings data)
    {
        settings = data;
        look = GetComponentInChildren<MouseLook>();
    }

    public void Take(ThrowableToken token)
    {
        if (held || !Camera.main) return;
        held = token;
        held.Hold(Camera.main.transform);
        HeldChanged?.Invoke(true);
    }

    void Update()
    {
        var mouse = Mouse.current;
        if (!held || mouse == null || !mouse.leftButton.wasPressedThisFrame) return;
        // MouseLook is switched off while a pop-up is open; clicks then belong to the pop-up.
        if (Time.timeScale <= 0f || MuseumFlow116.Protected || Cursor.lockState != CursorLockMode.Locked ||
            (look && !look.enabled)) return;

        var view = Camera.main.transform;
        float reach = .7f;
        // Start in front of any wall that is closer than the hand.
        if (Physics.SphereCast(view.position, .09f, view.forward, out var wall, reach,
                Physics.DefaultRaycastLayers, QueryTriggerInteraction.Ignore))
            reach = Mathf.Max(0f, wall.distance - .05f);
        held.Throw(view.position + view.forward * reach, view.forward * settings.throwSpeed + Vector3.up * settings.lift);
        held = null;
        HeldChanged?.Invoke(false);
    }
}
