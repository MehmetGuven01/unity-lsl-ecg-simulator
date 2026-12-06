using UnityEngine;
using TMPro;

/// <summary>
/// Displays the time elapsed since the scene was loaded, formatted as HH:MM:SS.
/// </summary>
public class SessionTimer : MonoBehaviour
{
    public TextMeshProUGUI timerText;

    void Update()
    {
        if (timerText != null)
        {
            float t = Time.timeSinceLevelLoad;
            int hours = (int)(t / 3600);
            int minutes = (int)((t / 60) % 60);
            int seconds = (int)(t % 60);

            timerText.text = string.Format("TIME: {0:00}:{1:00}:{2:00}", hours, minutes, seconds);
        }
    }
}