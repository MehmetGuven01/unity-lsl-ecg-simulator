using UnityEngine;
using TMPro;

/// <summary>
/// Signal Quality Index (SQI) relative to the simulation reference.
/// The noise level is computed as the mean absolute difference between the
/// clean reference channel and the noisy channel. This approach only works in
/// simulation; a real device has no clean reference signal.
/// </summary>
public class SignalQualityMonitor : MonoBehaviour
{
    public TextMeshProUGUI sqiText;

    private float currentSQI = 98f;
    private float targetSQI = 98f;

    private float errorSum = 0f;
    private int sampleCounter = 0;
    private float smoothedNoise = 0f;

    /// <summary>
    /// Called for every new sample (250 Hz).
    /// </summary>
    public void ProcessSignal(float rawSignal, float noisySignal, float filteredSignal)
    {
        errorSum += Mathf.Abs(noisySignal - rawSignal);
        sampleCounter++;

        // Noise is evaluated in blocks of 50 samples (5 updates per second at 250 Hz).
        if (sampleCounter >= 50)
        {
            float avgNoise = errorSum / sampleCounter;
            errorSum = 0f;
            sampleCounter = 0;

            // Exponential smoothing to suppress sudden jumps.
            smoothedNoise = Mathf.Lerp(smoothedNoise, avgNoise, 0.35f);

            // The mean absolute difference is typically ~0.06 with baseline noise
            // and ~0.25 with 50 Hz + muscle noise enabled.
            // With this scale the SQI settles around 92% and 67% respectively.
            targetSQI = Mathf.Clamp(100f - (smoothedNoise * 130f), 0f, 100f);
        }
    }

    void Update()
    {
        if (sqiText == null) return;

        // The displayed value eases toward the target.
        currentSQI = Mathf.Lerp(currentSQI, targetSQI, Time.deltaTime * 6f);
        int displayVal = Mathf.RoundToInt(currentSQI);

        if (displayVal < 75)
        {
            sqiText.text = $"<color=#FF3B30>▲ SQI: %{displayVal} (Artefakt / Düşük)</color>";
        }
        else
        {
            sqiText.text = $"<color=#00FF66>● SQI: %{displayVal} (Optimum)</color>";
        }
    }
}
