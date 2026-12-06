using System;
using System.Collections.Generic;
using UnityEngine;
using LSL;

/// <summary>
/// Connects to the ECG stream on the network via LSL and dispatches each incoming
/// sample to the plotting, filtering, R-peak detection and signal quality components.
/// Expected stream: 2 channels (CH1: clean ECG, CH2: noisy ECG) at 250 Hz.
/// </summary>
public class LSLReceiver : MonoBehaviour
{
    [Header("LSL Akış Ayarları")]
    [Tooltip("Name of the LSL stream to resolve (must match StreamInfo.name on the Python side).")]
    public string streamName = "BioSignal_ECG";

    [Header("Çizici (LineRenderer) Monitörleri")]
    public ECGGraph cleanPlotter;
    public ECGGraph noisyPlotter;
    public ECGGraph filteredPlotter;

    [Header("Biyosinyal Analiz & R-Peak")]
    public HeartRateDetector heartRateDetector;

    [Header("Sinyal Kalite İndeksi (SQI)")]
    public SignalQualityMonitor sqiMonitor;

    [Header("Filtreleme Ayarları")]
    [Tooltip("Moving average window size. At 250 Hz, 7 samples = 28 ms. This reduces 50 Hz mains noise to about 22% of its amplitude and smooths muscle noise. A window of 5 (20 ms, exactly one 50 Hz period) would cancel the 50 Hz component completely.")]
    public int filterWindowSize = 7;

    private StreamInlet inlet;
    private float[] sample;

    // Sliding window for the moving average. The running sum is kept separately
    // so each new average is computed in O(1).
    private Queue<float> filterBuffer = new Queue<float>();
    private float filterSum = 0f;

    void Start()
    {
        // The stream is resolved only once at scene start (2 s timeout),
        // so the Python publisher must be started before Unity.
        StreamInfo[] results = LSL.LSL.resolve_stream("name", streamName, 1, 2.0);
        if (results.Length > 0)
        {
            inlet = new StreamInlet(results[0]);
            // Buffer size is taken from the stream's channel count.
            sample = new float[results[0].channel_count()];

            Debug.Log($"<color=green>[LSL BAĞLANTISI BAŞARILI]</color> Akış bulundu: {streamName}");
        }
        else
        {
            Debug.LogWarning($"[LSL UYARI] '{streamName}' isimli akış bulunamadı! Python scriptini kontrol edin.");
        }
    }

    void Update()
    {
        if (inlet == null) return;

        // Process every sample that arrived since the last frame.
        // With a zero timeout the loop exits immediately once the buffer is empty.
        double timestamp;
        while ((timestamp = inlet.pull_sample(sample, 0.0)) != 0.0)
        {
            float cleanSignal = sample[0];
            float noisySignal = sample[1];

            if (cleanPlotter != null)
                cleanPlotter.AddSample(cleanSignal);

            if (noisyPlotter != null)
                noisyPlotter.AddSample(noisySignal);

            float filteredSignal = ApplyMovingAverage(noisySignal);
            if (filteredPlotter != null)
                filteredPlotter.AddSample(filteredSignal);

            // R-peak detection runs on the simulation's clean reference channel.
            if (heartRateDetector != null)
            {
                heartRateDetector.ProcessSample(cleanSignal);
            }

            if (sqiMonitor != null)
            {
                sqiMonitor.ProcessSignal(cleanSignal, noisySignal, filteredSignal);
            }
        }
    }

    /// <summary>
    /// Sliding-window moving average filter (FIR low-pass).
    /// </summary>
    private float ApplyMovingAverage(float newSample)
    {
        filterBuffer.Enqueue(newSample);
        filterSum += newSample;

        if (filterBuffer.Count > filterWindowSize)
        {
            filterSum -= filterBuffer.Dequeue();
        }

        return filterSum / filterBuffer.Count;
    }
}
