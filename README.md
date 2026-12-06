# Real-Time Synthetic ECG Monitor (Python + LSL + Unity)

A real-time ECG monitor simulation. A Python script generates a synthetic ECG signal and streams it over the network with [Lab Streaming Layer (LSL)](https://labstreaminglayer.org/). A Unity application receives the stream, filters it, detects heartbeats, calculates heart rate and visualizes everything like a bedside monitor.

> **Disclaimer:** This is an educational simulation built as a personal project. It is **not a medical device** and must not be used for diagnosis.

![Demo](docs/demo.gif)

## Features

- **Synthetic ECG generator:** P, Q, R, S and T waves modeled as a sum of Gaussian functions, streamed at 250 Hz
- **Live rhythm control:** switch between normal rhythm (75 BPM), tachycardia (130 BPM) and bradycardia (45 BPM) from the keyboard
- **Noise injection:** 50 Hz mains interference plus muscle (EMG) noise on demand
- **Three live traces:** clean signal, noisy signal and filtered signal
- **Moving average filter** that suppresses 50 Hz interference and muscle noise
- **R-peak detection** with refractory period and hysteresis, instantaneous BPM and rhythm classification
- **Signal Quality Index (SQI)** display
- **Animated 3D heart** and monitor beep synchronized with each detected beat

## How It Works

```
┌──────────────────────┐        LSL stream         ┌──────────────────────────────┐
│  Python              │   "BioSignal_ECG"         │  Unity                       │
│  ecg_lsl_stream.py   │ ────────────────────────▶ │  LSLReceiver                 │
│                      │   2 ch, 250 Hz, float32   │   ├─ ECGGraph (x3)           │
│  CH1: clean ECG      │   chunks of 5 samples     │   ├─ Moving average filter   │
│  CH2: noisy ECG      │                           │   ├─ HeartRateDetector       │
└──────────────────────┘                           │   └─ SignalQualityMonitor    │
                                                   └──────────────────────────────┘
```

**Signal generation.** Each wave is a Gaussian placed at a fixed position in the cardiac cycle. The signal is generated from a phase value (0–1) rather than from time, so changing the heart rate does not break the waveform; only the speed of the cycle changes. Samples are sent in chunks of 5 (50 packets per second), and send times are scheduled against a fixed reference to avoid timing drift.

**Filtering.** The noisy channel passes through a 7-sample moving average (28 ms at 250 Hz). This reduces the 50 Hz mains interference to about 22% of its amplitude and smooths random muscle noise. The window size is adjustable in the Inspector: a 5-sample window spans exactly one 50 Hz period (20 ms) and cancels the 50 Hz component completely, at the cost of less smoothing of muscle noise.

**R-peak detection.** A beat is detected when the signal rises above a threshold. A refractory period (250 ms) prevents the same QRS complex from being counted twice, and hysteresis prevents double detections from small fluctuations around the threshold. Time is derived from the sample count, so BPM stays accurate regardless of frame rate.

**Signal Quality Index.** The SQI shown on screen is a simulation-based indicator. It is computed from the mean absolute difference between the clean reference channel and the noisy channel. This is only possible in simulation, since a real device has no clean reference signal.

## Requirements

- Windows (the Python script uses `msvcrt` for keyboard input)
- Python 3 with the packages in `Python/requirements.txt`
- Unity 6.3 LTS (6000.3.20f1)
- [LSL4Unity](https://github.com/labstreaminglayer/LSL4Unity) 1.16.0 (already included in `Packages/`, no separate install needed)

## Getting Started

1. Install the Python dependencies:
   ```
   pip install -r Python/requirements.txt
   ```
2. Start the signal generator **first**. Run it from a real console window (double-click the file, or use `cmd`). **Do not run it from IDLE**, because keyboard input does not work there.
   ```
   python Python/ecg_lsl_stream.py
   ```
3. Open this folder in Unity Hub, open `Assets/Scenes/SampleScene.unity` and press **Play**. The console should show that the stream was found.
4. Click the Python console window to give it focus and use the keys below.

| Key | Action |
|-----|--------|
| `1` | Normal rhythm (75 BPM) |
| `2` | Tachycardia (130 BPM) |
| `3` | Bradycardia (45 BPM) |
| `G` | Toggle 50 Hz + muscle noise |
| `Q` | Quit |

## Project Structure

```
Assets/
  Scenes/SampleScene.unity    Main scene
  Scripts/
    LSLReceiver.cs            Receives the LSL stream and dispatches samples
    ECGGraph.cs               Scrolling ECG trace (LineRenderer)
    HeartRateDetector.cs      R-peak detection, BPM and rhythm classification
    SignalQualityMonitor.cs   Signal quality indicator
    HeartBeatAnimator.cs      3D heart beat animation
    SessionTimer.cs           Session timer
  Models/                     3D heart model
Packages/
  com.labstreaminglayer.lsl4unity/   LSL4Unity package (embedded)
Python/
  ecg_lsl_stream.py           Synthetic ECG generator and LSL publisher
  requirements.txt
```

## Limitations

- The ECG signal is synthetic; P-QRS-T durations scale with heart rate, which is a simplification.
- R-peak detection and SQI use the clean reference channel available only in simulation.
- The Unity side resolves the stream once at startup, so the Python script must be running before pressing Play.
- The user interface text is in Turkish.

## License

This project is licensed under the MIT License. See [LICENSE](LICENSE).

Third-party components:
- [LSL4Unity](https://github.com/labstreaminglayer/LSL4Unity) and liblsl, MIT License
- Heart monitor beep sound by Universfield on [Pixabay](https://pixabay.com/), Pixabay Content License

---

## Türkçe Özet

Gerçek zamanlı çalışan sentetik bir EKG monitörü simülasyonu. Python tarafı Gauss fonksiyonlarıyla P-QRS-T dalgalarını üretip LSL üzerinden 250 Hz'de yayınlar. Unity tarafı sinyali alır, hareketli ortalama filtresinden geçirir, R tepelerini tespit edip nabzı hesaplar ve ritmi (normal / taşikardi / bradikardi) sınıflandırır. Ekranda temiz, gürültülü ve filtrelenmiş sinyal grafikleri, sinyal kalite göstergesi, atan bir 3D kalp ve bip sesi bulunur.

**Çalıştırma:** Önce Python dosyasını çift tıklayarak ya da `cmd` üzerinden çalıştırın (IDLE'da klavye kontrolü çalışmaz), ardından Unity'de Play'e basın. Tuşlar: `1` normal, `2` taşikardi, `3` bradikardi, `G` gürültü, `Q` çıkış.

> Bu proje eğitim amaçlı bir simülasyondur, tıbbi cihaz değildir.
