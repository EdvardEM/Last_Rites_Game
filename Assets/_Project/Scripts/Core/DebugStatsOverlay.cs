using Unity.Profiling;
using UnityEngine;
using UnityEngine.InputSystem;
using UnityEngine.UI;

/// <summary>
/// Debug overlay: FPS, frame time, main-thread CPU time, alive enemies.
/// Toggle with F1. Averages over the last 60 frames.
/// Draws with its own uGUI canvas (no OnGUI) and rebuilds the text only a few
/// times per second, so it creates almost no garbage (old IMGUI version made
/// ~7 KB/frame and caused GC stutters).
/// </summary>
public class DebugStatsOverlay : MonoBehaviour
{
    private const int SampleCount = 60;

    [SerializeField] private EnemySpawner spawner;
    [SerializeField] private Key toggleKey = Key.F1;
    [SerializeField] private bool visible = true;
    [Tooltip("Text refreshes per second. Stats are still sampled every frame.")]
    [SerializeField] private float refreshRate = 4f;
    [SerializeField] private int fontSize = 18;
    [Tooltip("Game UI font. Empty = Unity built-in font.")]
    [SerializeField] private Font font;

    private readonly float[] frameTimes = new float[SampleCount];
    private int frameIndex;
    private int filled;
    private ProfilerRecorder mainThreadRecorder;
    private float refreshTimer;
    private Canvas canvas;
    private Text label;

    public float AvgFrameMs { get; private set; }
    public float WorstFrameMs { get; private set; }
    public float AvgMainThreadMs { get; private set; }

    private void Awake()
    {
        BuildCanvas();
        canvas.enabled = visible;
    }

    private void OnEnable()
    {
        mainThreadRecorder = ProfilerRecorder.StartNew(ProfilerCategory.Internal, "Main Thread", SampleCount);
        if (canvas != null)
            canvas.enabled = visible;
    }

    private void OnDisable()
    {
        mainThreadRecorder.Dispose();
        if (canvas != null)
            canvas.enabled = false;
    }

    private void OnDestroy()
    {
        if (canvas != null)
            Destroy(canvas.gameObject);
    }

    private void Update()
    {
        if (Keyboard.current != null && Keyboard.current[toggleKey].wasPressedThisFrame)
        {
            visible = !visible;
            canvas.enabled = visible;
            refreshTimer = 0f;
        }

        frameTimes[frameIndex] = Time.unscaledDeltaTime * 1000f;
        frameIndex = (frameIndex + 1) % SampleCount;
        filled = Mathf.Min(filled + 1, SampleCount);

        float sum = 0f, worst = 0f;
        for (int i = 0; i < filled; i++)
        {
            sum += frameTimes[i];
            worst = Mathf.Max(worst, frameTimes[i]);
        }
        AvgFrameMs = sum / Mathf.Max(1, filled);
        WorstFrameMs = worst;

        int count = mainThreadRecorder.Valid ? mainThreadRecorder.Count : 0;
        if (count > 0)
        {
            double ns = 0;
            for (int i = 0; i < count; i++)
                ns += mainThreadRecorder.GetSample(i).Value;
            AvgMainThreadMs = (float)(ns / count * 1e-6);
        }

        if (!visible)
            return;

        refreshTimer -= Time.unscaledDeltaTime;
        if (refreshTimer > 0f)
            return;
        refreshTimer = 1f / Mathf.Max(0.1f, refreshRate);

        int alive = spawner != null ? spawner.AliveCount : 0;
        label.text = $"FPS {1000f / Mathf.Max(0.01f, AvgFrameMs):0}   frame {AvgFrameMs:0.0} ms (worst {WorstFrameMs:0.0})\n"
                   + $"CPU main {AvgMainThreadMs:0.0} ms   enemies {alive}";
    }

    private void BuildCanvas()
    {
        var root = new GameObject("DebugStatsCanvas");
        root.transform.SetParent(transform, false);
        canvas = root.AddComponent<Canvas>();
        canvas.renderMode = RenderMode.ScreenSpaceOverlay;
        canvas.sortingOrder = 1000;
        var scaler = root.AddComponent<CanvasScaler>();
        scaler.uiScaleMode = CanvasScaler.ScaleMode.ConstantPixelSize;

        var textGo = new GameObject("Stats");
        textGo.transform.SetParent(root.transform, false);
        label = textGo.AddComponent<Text>();
        label.font = font != null ? font : Resources.GetBuiltinResource<Font>("LegacyRuntime.ttf");
        label.fontSize = fontSize;
        label.alignment = TextAnchor.UpperRight;
        label.color = Color.white;
        label.raycastTarget = false;
        label.horizontalOverflow = HorizontalWrapMode.Overflow;
        label.verticalOverflow = VerticalWrapMode.Overflow;

        var shadow = textGo.AddComponent<Shadow>();
        shadow.effectColor = new Color(0f, 0f, 0f, 0.8f);

        RectTransform rt = label.rectTransform;
        rt.anchorMin = rt.anchorMax = rt.pivot = new Vector2(1f, 1f);
        rt.anchoredPosition = new Vector2(-10f, -10f);
        rt.sizeDelta = new Vector2(610f, 60f);
    }
}
