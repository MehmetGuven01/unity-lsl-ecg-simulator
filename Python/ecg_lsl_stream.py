"""
Synthetic ECG publisher (LSL).

Generates P, Q, R, S and T waves as a sum of Gaussian functions and publishes
them as a two-channel LSL stream at 250 Hz:
    CH1: clean ECG
    CH2: noisy ECG

The rhythm (normal / tachycardia / bradycardia) and 50 Hz mains + muscle
noise can be toggled live from the keyboard.

Note: keyboard input uses msvcrt, so this script runs on Windows only.
"""

import time
import math
import msvcrt
import numpy as np
from pylsl import StreamInfo, StreamOutlet

# --- LSL stream definition ---
SAMPLING_RATE = 250  # Hz
CHUNK_SIZE = 5       # Samples per packet (250 / 5 = 50 packets per second)

info = StreamInfo(
    name='BioSignal_ECG',  # Unity resolves the stream by this name
    type='ECG',
    channel_count=2,
    nominal_srate=SAMPLING_RATE,
    channel_format='float32',
    source_id='synthetic_ecg_source'
)
outlet = StreamOutlet(info, chunk_size=CHUNK_SIZE)


def generate_ecg_point(phase):
    """
    Return a single ECG sample for a position within the cardiac cycle (phase: 0.0–1.0).

    Each wave is a Gaussian: amplitude * exp(-(phase - center)^2 / (2 * width^2)).
    Centers set where each wave occurs in the cycle; widths set its duration.
    """
    p = 0.25 * np.exp(-((phase - 0.20) ** 2) / (2 * (0.03 ** 2)))
    q = -0.15 * np.exp(-((phase - 0.35) ** 2) / (2 * (0.015 ** 2)))
    r = 1.20 * np.exp(-((phase - 0.40) ** 2) / (2 * (0.02 ** 2)))
    s = -0.25 * np.exp(-((phase - 0.45) ** 2) / (2 * (0.015 ** 2)))
    t_wave = 0.35 * np.exp(-((phase - 0.70) ** 2) / (2 * (0.05 ** 2)))
    return float(p + q + r + s + t_wave)


# --- Control variables ---
bpm = 75.0
noise_boost = False
interval = 1.0 / SAMPLING_RATE               # Time between samples (4 ms)
chunk_interval = CHUNK_SIZE / SAMPLING_RATE  # Duration of one packet (20 ms)

print("=" * 60)
print("[LSL YAYINCI AKTİF] 250 Hz kesintisiz akış...")
print(" [1] : Normal Ritim (75 BPM)")
print(" [2] : Taşikardi (130 BPM)")
print(" [3] : Bradikardi (45 BPM)")
print(" [G] : 50Hz Şebeke & Kas Gürültüsü Enjeksiyonu")
print(" [Q] : Çıkış")
print("=" * 60)

# The signal is generated from phase rather than time: when the BPM changes,
# the waveform continues without a jump; only the speed of the cycle changes.
phase = 0.0

# A separate absolute time counter keeps the 50 Hz noise continuous.
t = 0.0

# Send times are scheduled against a fixed reference, so delays from processing
# time and sleep inaccuracy do not accumulate (no drift).
next_send_time = time.time()

try:
    while True:
        # Non-blocking keyboard input
        if msvcrt.kbhit():
            key = msvcrt.getch().decode('utf-8', errors='ignore').lower()
            if key == '1':
                bpm = 75.0
                print(f">> Durum: NORMAL RİTİM ({int(bpm)} BPM)")
            elif key == '2':
                bpm = 130.0
                print(f">> Durum: TAŞİKARDİ ({int(bpm)} BPM)")
            elif key == '3':
                bpm = 45.0
                print(f">> Durum: BRADİKARDİ ({int(bpm)} BPM)")
            elif key == 'g':
                noise_boost = not noise_boost
                durum = "AKTİF (+50Hz Parazit)" if noise_boost else "KAPALI"
                print(f">> Gürültü Enjeksiyonu: {durum}")
            elif key == 'q':
                break

        # Generate one packet of samples
        chunk_data = []
        for _ in range(CHUNK_SIZE):
            heart_rate_hz = bpm / 60.0
            phase = (phase + heart_rate_hz * interval) % 1.0

            clean_signal = generate_ecg_point(phase)

            if noise_boost:
                # 50 Hz mains interference + white noise as an approximation of muscle (EMG) noise
                noise_50hz = 0.35 * math.sin(2 * math.pi * 50.0 * t)
                muscle_noise = float(np.random.normal(0, 0.18))
                noisy_signal = clean_signal + noise_50hz + muscle_noise
            else:
                # Low-level baseline noise (standard deviation 0.08)
                noisy_signal = clean_signal + float(np.random.normal(0, 0.08))

            chunk_data.append([clean_signal, noisy_signal])
            t += interval

        outlet.push_chunk(chunk_data)

        # Wait until the target time of the next packet
        next_send_time += chunk_interval
        sleep_duration = next_send_time - time.time()
        if sleep_duration > 0:
            time.sleep(sleep_duration)

except KeyboardInterrupt:
    print("\n[DURDURULDU]")
