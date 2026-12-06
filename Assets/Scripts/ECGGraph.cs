using UnityEngine;

/// <summary>
/// Draws a scrolling ECG trace with a LineRenderer. Each new sample is appended
/// at the right edge and older samples shift to the left.
/// At 250 Hz, 500 points show a window of about 2 seconds.
/// </summary>
[RequireComponent(typeof(LineRenderer))]
public class ECGGraph : MonoBehaviour
{
    [Header("Grafik Ayarları")]
    [Tooltip("Number of samples kept on the graph.")]
    public int maxPoints = 500;

    [Tooltip("Horizontal width of the graph in world units.")]
    public float xRange = 10f;

    [Tooltip("Vertical scale multiplier for signal amplitude.")]
    public float yMultiplier = 1.5f;

    private LineRenderer lineRenderer;
    private float[] yValues;
    private Vector3[] positions;

    void Awake()
    {
        lineRenderer = GetComponent<LineRenderer>();
        // Local space: the graph moves together with its parent object.
        lineRenderer.useWorldSpace = false;
        lineRenderer.positionCount = maxPoints;

        yValues = new float[maxPoints];
        positions = new Vector3[maxPoints];

        // X coordinates are fixed and centered on the object.
        for (int i = 0; i < maxPoints; i++)
        {
            float x = ((float)i / (maxPoints - 1)) * xRange - (xRange / 2f);
            positions[i] = new Vector3(x, 0f, 0f);
        }
        lineRenderer.SetPositions(positions);
    }

    public void AddSample(float newY)
    {
        for (int i = 0; i < maxPoints - 1; i++)
        {
            yValues[i] = yValues[i + 1];
            positions[i].y = yValues[i] * yMultiplier;
        }

        yValues[maxPoints - 1] = newY;
        positions[maxPoints - 1].y = newY * yMultiplier;

        lineRenderer.SetPositions(positions);
    }
}
