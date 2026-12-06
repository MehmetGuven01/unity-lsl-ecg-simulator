using UnityEngine;
using TMPro;

/// <summary>
/// Threshold-based R-peak detector. Computes instantaneous BPM from the RR interval
/// and classifies the rhythm as normal, tachycardia or bradycardia.
/// Triggers the heart animation and the beep sound on every detected beat.
/// </summary>
public class HeartRateDetector : MonoBehaviour
{
    [Header("UI Bağlantıları")]
    public TextMeshProUGUI bpmText;
    public TextMeshProUGUI statusText;

    [Header("Ses Bağlantısı")]
    public AudioSource beepSound;

    [Header("3D Kalp Bağlantısı")]
    public HeartBeatAnimator heartAnimator;

    [Header("R-Peak Algoritma Parametreleri")]
    [Tooltip("Amplitude threshold for accepting an R-peak.")]
    public float threshold = 0.85f;

    [Tooltip("Time in seconds after an R-peak during which no new peak is accepted. Prevents counting the same QRS complex twice.")]
    public float refractoryPeriod = 0.25f;

    [Tooltip("Sampling rate of the stream in Hz. Time is derived from the sample count, not from frame time.")]
    public float samplingRate = 250f;

    private float lastPeakTime = -1f;
    private float currentBpm = 75f;
    private bool isAboveThreshold = false;
    private float totalTime = 0f;

    public void ProcessSample(float sample)
    {
        // Sample-based time keeps RR intervals accurate even when the frame rate fluctuates.
        totalTime += 1.0f / samplingRate;

        // A rising crossing of the threshold is a peak candidate.
        if (sample >= threshold && !isAboveThreshold)
        {
            if (lastPeakTime < 0f || (totalTime - lastPeakTime) >= refractoryPeriod)
            {
                if (lastPeakTime > 0f)
                {
                    float rrInterval = totalTime - lastPeakTime;

                    // RR intervals outside the physiologically plausible range (24–400 BPM) are ignored.
                    if (rrInterval >= 0.15f && rrInterval <= 2.5f)
                    {
                        float instantBpm = 60.0f / rrInterval;
                        currentBpm = (currentBpm == 0f) ? instantBpm : Mathf.Lerp(currentBpm, instantBpm, 0.85f);
                        UpdateBpmUI(Mathf.RoundToInt(currentBpm));
                    }
                }

                if (heartAnimator != null)
                {
                    heartAnimator.Beat();
                }

                if (beepSound != null)
                {
                    beepSound.Play();
                }

                lastPeakTime = totalTime;
            }
            isAboveThreshold = true;
        }
        // Hysteresis: no new peak is searched for until the signal drops below half the threshold.
        // This prevents small fluctuations around the threshold from causing double detections.
        else if (sample < threshold * 0.5f)
        {
            isAboveThreshold = false;
        }
    }

    private void UpdateBpmUI(int bpm)
    {
        if (bpmText != null)
        {
            bpmText.text = $"BPM: {bpm}";
        }

        if (statusText != null)
        {
            if (bpm > 100)
            {
                statusText.text = "UYARI: TAŞİKARDİ";
                statusText.color = new Color(1f, 0.25f, 0.25f);
                if (bpmText != null) bpmText.color = new Color(1f, 0.25f, 0.25f);
            }
            else if (bpm < 60)
            {
                statusText.text = "UYARI: BRADİKARDİ";
                statusText.color = new Color(1f, 0.8f, 0.2f);
                if (bpmText != null) bpmText.color = new Color(1f, 0.8f, 0.2f);
            }
            else
            {
                statusText.text = "RİTİM: NORMAL";
                statusText.color = new Color(0.2f, 1f, 0.4f);
                if (bpmText != null) bpmText.color = new Color(0.2f, 1f, 0.4f);
            }
        }
    }
}
