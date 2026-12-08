using System.Collections;
using System.Collections.Generic;
using System.Runtime.CompilerServices;
using Unity.VisualScripting.InputSystem;
using UnityEngine;
using UnityEngine.InputSystem;

public class InputHandler : MonoBehaviour
{
    [SerializeField] private PlayerController playerController;

    private InputAction move, jump, interact, submit;
    public bool LastInputWasGamepad { get; private set; }
    void Start()
    {
        // Locate and bind the Move and Jump actions from the active Input System asset
        move = InputSystem.actions.FindAction("Move");
        jump = InputSystem.actions.FindAction("Jump");
        interact = InputSystem.actions.FindAction("Interact");
        submit = InputSystem.actions.FindAction("Submit");
    }

    void Update()
    {
        // Read 2D directional input, defaults to 0 if action is missing
        Vector2 inputVector = move != null ? move.ReadValue<Vector2>() : Vector2.zero;

        // send input vector to the player physics controller each frame
        playerController.Move(inputVector);

        if (jump != null) {

            // Initial press trigger jump input buffering
            if (jump.WasPressedThisFrame())
            {
                playerController.Jump();
            }

            // Release allows for variable jump heights (see bottom of playerController)
            else if (jump.WasReleasedThisFrame()) 
            {
                playerController.JumpCancelled();
            }
        }
    }

    public bool AdvancePressedThisFrame()
    {
        if (interact != null && interact.WasPressedThisFrame())
        {
            LastInputWasGamepad = interact.activeControl?.device is Gamepad;
            return true;
        }
        if (submit != null && submit.WasPressedThisFrame())
        {
            LastInputWasGamepad = submit.activeControl?.device is Gamepad;
            return true;
        }
        return false;
    }

    public bool PausePressedThisFrame()
    {
        bool keyboardPause = Keyboard.current != null && Keyboard.current.tabKey.wasPressedThisFrame;
        bool gamepadPause = Gamepad.current != null && Gamepad.current.startButton.wasPressedThisFrame;
        if (keyboardPause || gamepadPause)
        {
            LastInputWasGamepad = gamepadPause;
            return true;
        }
        return false;
    }
}
