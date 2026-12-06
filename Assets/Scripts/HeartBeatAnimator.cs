using UnityEngine;
using System.Collections;

/// <summary>
/// Applies a beat animation to the 3D heart model: a short expansion (systole)
/// followed by a return to the original size (diastole).
/// HeartRateDetector calls Beat() on every detected R-peak.
/// </summary>
public class HeartBeatAnimator : MonoBehaviour
{
    [Header("Kalp Atım Efekti")]
    [Tooltip("Scale multiplier at the peak of a beat (1.50 = 50% larger).")]
    public float beatScaleMultiplier = 1.50f;

    [Tooltip("Total duration of one beat in seconds: half expansion, half contraction.")]
    public float beatDuration = 0.12f;

    private Vector3 baseScale;
    private Coroutine currentBeatRoutine;

    // The original scale is cached in Awake so the correct size is used
    // even if another component calls Beat() during its own Start.
    void Awake()
    {
        baseScale = transform.localScale;
    }

    void Start()
    {
        if (baseScale == Vector3.zero)
            baseScale = transform.localScale;
    }

    public void Beat()
    {
        if (baseScale == Vector3.zero)
            baseScale = transform.localScale;

        // A new beat interrupts the previous animation,
        // so animations do not overlap at high heart rates.
        if (currentBeatRoutine != null)
            StopCoroutine(currentBeatRoutine);

        currentBeatRoutine = StartCoroutine(PumpRoutine());
    }

    private IEnumerator PumpRoutine()
    {
        Vector3 peakScale = baseScale * beatScaleMultiplier;
        float halfTime = beatDuration / 2.0f;

        // Systole: base scale to peak scale.
        // Time.deltaTime keeps the duration independent of frame rate.
        float t = 0f;
        while (t < halfTime)
        {
            transform.localScale = Vector3.Lerp(baseScale, peakScale, t / halfTime);
            t += Time.deltaTime;
            yield return null;
        }
        transform.localScale = peakScale;

        // Diastole: peak scale back to base scale.
        t = 0f;
        while (t < halfTime)
        {
            transform.localScale = Vector3.Lerp(peakScale, baseScale, t / halfTime);
            t += Time.deltaTime;
            yield return null;
        }
        transform.localScale = baseScale;
    }
}
