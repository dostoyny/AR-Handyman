using UnityEngine;

/// <summary>
/// Provides haptic vibration patterns for controller feedback.
/// Used to confirm actions: point placed, anchor saved, tool switched.
/// </summary>
public class HapticFeedback : MonoBehaviour
{
    [Header("Vibration Presets")
    [SerializeField, Range(0f, 1f)] private float lightIntensity = 0.15f;
    [SerializeField, Range(0f, 1f)] private float mediumIntensity = 0.4f;
    [SerializeField, Range(0f, 1f)] private float heavyIntensity = 0.8f;

    [SerializeField] private float defaultDuration = 0.1f;

    #region Public API

    /// <summary>
    /// Light tap: used for UI hover, menu navigation.
    /// </summary>
    public void Light(OVRInput.Controller controller = OVRInput.Controller.RTouch)
    {
        OVRInput.SetControllerVibration(lightIntensity, lightIntensity, controller);
        StartCoroutine(StopAfter(controller, defaultDuration * 0.5f));
    }

    /// <summary>
    /// Medium pulse: used for point placement, tool activation.
    /// </summary>
    public void Medium(OVRInput.Controller controller = OVRInput.Controller.RTouch)
    {
        OVRInput.SetControllerVibration(mediumIntensity, mediumIntensity, controller);
        StartCoroutine(StopAfter(controller, defaultDuration));
    }

    /// <summary>
    /// Heavy rumble: used for errors, anchor save confirmation.
    /// </summary>
    public void Heavy(OVRInput.Controller controller = OVRInput.Controller.RTouch)
    {
        OVRInput.SetControllerVibration(heavyIntensity, heavyIntensity, controller);
        StartCoroutine(StopAfter(controller, defaultDuration * 2f));
    }

    /// <summary>
    /// Plays a pattern of haptic pulses.
    /// </summary>
    public void Pattern(int pulses, OVRInput.Controller controller = OVRInput.Controller.RTouch)
    {
        StartCoroutine(PlayPattern(pulses, controller));
    }

    /// <summary>
    /// Stops all haptic feedback.
    /// </summary>
    public void Stop(OVRInput.Controller controller = OVRInput.Controller.RTouch)
    {
        OVRInput.SetControllerVibration(0, 0, controller);
    }

    #endregion

    #region Private Methods

    private System.Collections.IEnumerator StopAfter(OVRInput.Controller controller, float seconds)
    {
        yield return new WaitForSeconds(seconds);
        OVRInput.SetControllerVibration(0, 0, controller);
    }

    private System.Collections.IEnumerator PlayPattern(int pulses, OVRInput.Controller controller)
    {
        for (int i = 0; i < pulses; i++)
        {
            OVRInput.SetControllerVibration(mediumIntensity, mediumIntensity, controller);
            yield return new WaitForSeconds(defaultDuration);
            OVRInput.SetControllerVibration(0, 0, controller);
            yield return new WaitForSeconds(defaultDuration * 0.5f);
        }
    }

    #endregion
}