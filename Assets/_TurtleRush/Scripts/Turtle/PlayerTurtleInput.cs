using UnityEngine;
using UnityEngine.InputSystem;

/// <summary>
/// Čte klávesnici / gamepad (nový Input System, v Unity 6 je výchozí) a posílá vstup do TurtleController.
/// Ovládání: W/S nebo šipky = plyn/brzda, A/D = zatáčení, Mezerník = skok, R = návrat na trať.
/// Gamepad: RT/LT = plyn/brzda, levá páčka = zatáčení, A (South) = skok, Y (North) = návrat.
/// </summary>
[RequireComponent(typeof(TurtleController))]
public class PlayerTurtleInput : MonoBehaviour
{
    TurtleController controller;
    RacerProgress racer;

    void Awake()
    {
        controller = GetComponent<TurtleController>();
        racer = GetComponent<RacerProgress>();
    }

    void Update()
    {
        float throttle = 0f, steer = 0f;
        bool jump = false, respawn = false;

        Keyboard kb = Keyboard.current;
        if (kb != null)
        {
            if (kb.wKey.isPressed || kb.upArrowKey.isPressed) throttle += 1f;
            if (kb.sKey.isPressed || kb.downArrowKey.isPressed) throttle -= 1f;
            if (kb.dKey.isPressed || kb.rightArrowKey.isPressed) steer += 1f;
            if (kb.aKey.isPressed || kb.leftArrowKey.isPressed) steer -= 1f;
            jump |= kb.spaceKey.wasPressedThisFrame;
            respawn |= kb.rKey.wasPressedThisFrame;
        }

        Gamepad gp = Gamepad.current;
        if (gp != null)
        {
            throttle += gp.rightTrigger.ReadValue() - gp.leftTrigger.ReadValue();
            steer += gp.leftStick.x.ReadValue();
            jump |= gp.buttonSouth.wasPressedThisFrame;
            respawn |= gp.buttonNorth.wasPressedThisFrame;
        }

        controller.SetInput(throttle, steer, jump);

        if (respawn && racer != null && RaceManager.Instance != null)
            RaceManager.Instance.RespawnRacer(racer);
    }
}
