using UnityEngine;
using System;

/// <summary>
/// Routes input between Touch Plus controllers and hand tracking.
/// Automatically switches to hand tracking when controllers are
/// put down for >1.5 seconds.
/// </summary>
public class InputRouter : MonoBehaviour
{
    [Header("Switching")"]
    [SerializeField, Tooltip("Seconds before switching to hand tracking")]
    private float controllerDownTimeout = 1.5f;

    [Header("State")]
    public bool IsHandTrackingActive { get; private set; }
    public bool IsControllerActive => !IsHandTrackingActive;

    [Header("Events")]
    public event Action<InputMode> OnInputModeChanged;

    private float _controllerDownTimer;
    private InputMode _currentMode = InputMode.Controller;

    public enum InputMode
    {
        Controller,
        HandTracking
    }

    #region Unity Lifecycle

    private void Update()
    {
        DetectControllerPresence();
    }

    #endregion

    #region Public API

    /// <summary>
    /// Gets the current ray origin for pointing/selection.
    /// </summary>
    public (Vector3 position, Vector3 direction) GetAimRay()
    {
        if (IsHandTrackingActive)
        {
            // Use index finger tip as ray origin
            var hand = OVRInput.GetDominantHand();
            Vector3 tipPos = OVRInput.GetLocalHandPosition(OVRInput.Hand.HandRight);
            Vector3 tipDir = OVRInput.GetLocalHandRotation(OVRInput.Hand.HandRight) * Vector3.forward;
            return (tipPos, tipDir);
        }
        else
        {
            Vector3 ctrlPos = OVRInput.GetControllerPosition(OVRInput.Controller.RTouch);
            Quaternion ctrlRot = OVRInput.GetLocalControllerRotation(OVRInput.Controller.RTouch);
            Vector3 fwd = ctrlRot * Vector3.forward;
            return (ctrlPos, fwd);
        }
    }

    /// <summary>
    /// Returns the world-space position for the grab/interact action.
    /// </summary>
    public Vector3 GetInteractPosition()
    {
        if (IsHandTrackingActive)
        {
            return OVRInput.GetLocalHandPosition(OVRInput.Hand.HandRight);
        }
        return OVRInput.GetControllerPosition(OVRInput.Controller.RTouch);
    }

    /// <summary>
    /// Reads the primary action (trigger or pinch).
    /// </summary>
    public bool GetPrimaryActionDown()
    {
        if (IsHandTrackingActive)
            return OVRInput.GetDown(OVRInput.Button.PrimaryHandTrigger);

        return OVRInput.GetDown(OVRInput.Button.PrimaryIndexTrigger);
    }

    /// <summary>
    /// Reads the secondary action (grip or fist).
    /// </summary>
    public bool GetSecondaryActionDown()
    {
        if (IsHandTrackingActive)
            return OVRInput.GetDown(OVRInput.Button.PrimaryHandGrip);

        return OVRInput.GetDown(OVRInput.Button.PrimaryHandTrigger);
    }

    /// <summary>
    /// Reads the fine adjustment value (joystick or thumb spread).
    /// Returns -1 to 1 range.
    /// </summary>
    public float GetFineAdjustValue()
    {
        if (IsHandTrackingActive)
        {
            // Pinch strength as analog input
            return OVRInput.Get(OVRInput.Axis1D.PrimaryHandTrigger);
        }
        return OVRInput.Get(OVRInput.Axis2D.PrimaryThumbstick).x;
    }

    #endregion

    #region Private Methods

    private void DetectControllerPresence()
    {
        bool controllerPresent = OVRInput.IsControllerConnected(OVRInput.Controller.RTouch);

        if (!controllerPresent)
        {
            _controllerDownTimer += Time.deltaTime;
            if (_controllerDownTimer >= controllerDownTimeout && _currentMode != InputMode.HandTracking)
            {
                SetMode(InputMode.HandTracking);
            }
        }
        else
        {
            _controllerDownTimer = 0f;
            if (_currentMode != InputMode.Controller)
            {
                SetMode(InputMode.Controller);
            }
        }
    }

    private void SetMode(InputMode newMode)
    {
        _currentMode = newMode;
        IsHandTrackingActive = (newMode == InputMode.HandTracking);
        Debug.Log($"[InputRouter] Switched to: {newMode}");
        OnInputModeChanged?.Invoke(newMode);
    }

    #endregion
}