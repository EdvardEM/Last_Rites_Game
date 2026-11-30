using System;
using System.Collections.Generic;
using System.IO;
using System.Text;
using Unity.Profiling;
using Unity.Profiling.LowLevel;
using Unity.Profiling.LowLevel.Unsafe;
using UnityEngine;

/// <summary>
/// Automated perf test. Keeps the enemy cap full, records every frame time, writes stats, quits.
/// Build: Cathedral.exe -perftest [-perfout path] [-perfseconds 20]
/// Editor: add this component in play mode (set quitWhenDone = false).
/// Player cannot die or level up during the test (contact sensor + level-up UI off).
/// Development builds + editor also record engine profiler markers (player loop phases,
/// GC, present waits, ...) per frame and list what each spike frame spent its time on.
/// </summary>
public class PerfTestMode : MonoBehaviour
{
    private const int MaxFrames = 12000;

    // Player loop phases partition the frame; the extras name common spike sources.
    private static readonly string[] PhasePrefixes =
        { "Initialization.", "EarlyUpdate.", "FixedUpdate.", "PreUpdate.", "Update.", "PreLateUpdate.", "PostLateUpdate.", "TimeUpdate." };
    private static readonly string[] ExtraMarkers =
    {
        "PlayerLoop", "GC.Collect", "GarbageCollector.CollectIncremental", "Physics.SyncTransforms", "NavMeshManager",
        "WaitForLastPresentation", "DXGI.WaitOnSwapChain", "GfxDeviceD3D12.WaitForLastPresentation",
        "Gfx.WaitForPresentOnGfxThread", "Gfx.PresentFrame", "Gfx.WaitForGfxCommandsFromMainThread",
        "Shader.CreateGPUProgram", "CreateGPUProgram", "WaitForTargetFPS", "Semaphore.WaitForSignal",
        "UGUI.Rendering.UpdateBatches", "Inl_UniversalRenderTotal", "CullScriptable", "Shadows.PrepareDrawShadows",
    };

    public string outputPath;
    public float warmupSeconds = 3f;
    public float testSeconds = 20f;
    public bool quitWhenDone = true;
    [Tooltip("-1 = keep GameManager's setting. Else QualitySettings.vSyncCount for the test (-perfvsync).")]
    public int vSyncOverride = -1;
    [Tooltip("0 = keep GameManager's setting. Else Application.targetFrameRate for the test (-perffps, -1 = uncapped).")]
    public int fpsOverride;
    [Tooltip("Control run: no enemies, no shots (-perfidle). Hitches here are not caused by game load.")]
    public bool idle;

    private readonly float[] frameMs = new float[MaxFrames];
    private int count;
    private float timer;
    private float topUpTimer;
    private bool recording;
    private bool done;
    private EnemySpawner spawner;
    private long aliveSum;

    private ProfilerRecorder[] recorders = Array.Empty<ProfilerRecorder>();
    private string[] recorderNames = Array.Empty<string>();
    private float[] markerMs = Array.Empty<float>();

    [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.AfterSceneLoad)]
    private static void Boot()
    {
        string[] args = Environment.GetCommandLineArgs();
        if (Array.IndexOf(args, "-perftest") < 0)
            return;

        var test = new GameObject("PerfTestMode").AddComponent<PerfTestMode>();
        test.outputPath = ArgValue(args, "-perfout") ?? Path.Combine(Application.persistentDataPath, "perftest.txt");
        if (float.TryParse(ArgValue(args, "-perfseconds"), out float seconds))
            test.testSeconds = seconds;
        if (int.TryParse(ArgValue(args, "-perfvsync"), out int vsync))
            test.vSyncOverride = vsync;
        if (int.TryParse(ArgValue(args, "-perffps"), out int fps))
            test.fpsOverride = fps;
        test.idle = Array.IndexOf(args, "-perfidle") >= 0;
    }

    private static string ArgValue(string[] args, string key)
    {
        int i = Array.IndexOf(args, key);
        return i >= 0 && i + 1 < args.Length ? args[i + 1] : null;
    }

    private void Awake()
    {
        // In Awake: an unfocused editor never reaches Start otherwise.
        Application.runInBackground = true;
    }

    private void Start()
    {
        // Start runs after GameManager.Awake, so these overrides win.
        if (vSyncOverride >= 0)
            QualitySettings.vSyncCount = vSyncOverride;
        if (fpsOverride != 0)
            Application.targetFrameRate = fpsOverride;

        spawner = FindAnyObjectByType<EnemySpawner>();
        var levelUp = FindAnyObjectByType<LevelUpController>();
        if (levelUp != null)
            levelUp.enabled = false;
        var contact = FindAnyObjectByType<PlayerContactSensor>();
        if (contact != null)
            contact.enabled = false;

        if (idle)
        {
            if (spawner != null)
                spawner.StopSpawning();
            spawner = null; // no top-ups
            var weapons = FindAnyObjectByType<PlayerWeapons>();
            if (weapons != null)
                weapons.enabled = false;
        }
    }

    private void OnDestroy()
    {
        foreach (var r in recorders)
            r.Dispose();
    }

    private void Update()
    {
        if (done)
            return;

        float dt = Time.unscaledDeltaTime;
        timer += dt;

        // Keep the alive cap full so the test always runs at max load.
        topUpTimer -= dt;
        if (topUpTimer <= 0f && spawner != null)
        {
            topUpTimer = 0.5f;
            spawner.SpawnBurst(500);
        }

        if (!recording)
        {
            if (timer >= warmupSeconds)
            {
                // After warmup every marker has fired at least once, so all are discoverable.
                StartMarkerRecorders();
                recording = true;
                timer = 0f;
            }
            return;
        }

        // unscaledDeltaTime and LastValue both describe the previous frame.
        if (count < MaxFrames)
        {
            frameMs[count] = dt * 1000f;
            int baseIndex = count * recorders.Length;
            for (int m = 0; m < recorders.Length; m++)
            {
                // Render-thread markers can report garbage when they had no sample last frame.
                long ns = recorders[m].LastValue;
                markerMs[baseIndex + m] = ns > 0 && ns < 10_000_000_000L ? ns * 1e-6f : 0f;
            }
            count++;
        }
        if (spawner != null)
            aliveSum += spawner.AliveCount;

        if (timer >= testSeconds)
            Finish();
    }

    private void StartMarkerRecorders()
    {
        var handles = new List<ProfilerRecorderHandle>();
        ProfilerRecorderHandle.GetAvailable(handles);
        var recs = new List<ProfilerRecorder>();
        var names = new List<string>();
        foreach (var h in handles)
        {
            ProfilerRecorderDescription d = ProfilerRecorderHandle.GetDescription(h);
            if (d.UnitType != ProfilerMarkerDataUnit.TimeNanoseconds || !IsWanted(d.Name) || names.Contains(d.Name))
                continue;
            var rec = new ProfilerRecorder(h, 1, ProfilerRecorderOptions.Default);
            rec.Start();
            recs.Add(rec);
            names.Add(d.Name);
        }
        recorders = recs.ToArray();
        recorderNames = names.ToArray();
        markerMs = new float[MaxFrames * recorders.Length];
    }

    private static bool IsWanted(string name)
    {
        if (Array.IndexOf(ExtraMarkers, name) >= 0)
            return true;
        foreach (string p in PhasePrefixes)
            if (name.StartsWith(p, StringComparison.Ordinal))
                return true;
        return false;
    }

    private void Finish()
    {
        done = true;
        File.WriteAllText(outputPath, BuildReport());
        Debug.Log($"PerfTestMode: wrote {outputPath}");
        if (!quitWhenDone)
            return;
#if UNITY_EDITOR
        UnityEditor.EditorApplication.isPlaying = false;
#else
        Application.Quit();
#endif
    }

    private string BuildReport()
    {
        var sorted = new float[count];
        Array.Copy(frameMs, sorted, count);
        Array.Sort(sorted);
        float sum = 0f;
        for (int i = 0; i < count; i++)
            sum += frameMs[i];
        float median = count > 0 ? sorted[count / 2] : 0f;

        int Over(float ms)
        {
            int n = 0;
            for (int i = 0; i < count; i++)
                if (frameMs[i] > ms)
                    n++;
            return n;
        }

        var sb = new StringBuilder();
        Resolution r = Screen.currentResolution;
        sb.AppendLine($"editor={Application.isEditor} dev={Debug.isDebugBuild} api={SystemInfo.graphicsDeviceType} screen={Screen.width}x{Screen.height} " +
                      $"mode={Screen.fullScreenMode} refresh={r.refreshRateRatio.value:0} targetFps={Application.targetFrameRate} " +
                      $"vsync={QualitySettings.vSyncCount} physicsMode={Physics.simulationMode}");
        sb.AppendLine($"frames={count} seconds={testSeconds:0} idle={idle} avgAlive={(count > 0 ? aliveSum / count : 0)} markersRecorded={recorders.Length}");
        if (count == 0)
            return sb.ToString();
        sb.AppendLine($"mean={sum / count:0.00}ms median={median:0.00} p99={sorted[(int)(count * 0.99f)]:0.00} " +
                      $"p99.9={sorted[(int)(count * 0.999f)]:0.00} max={sorted[count - 1]:0.00}");
        sb.AppendLine($"over8ms={Over(8f)} over12ms={Over(12f)} over16.7ms={Over(16.7f)} over2xMedian={Over(median * 2f)}");
        sb.Append("worst10:");
        for (int i = 1; i <= Math.Min(10, count); i++)
            sb.Append($" {sorted[count - i]:0.0}");
        sb.AppendLine();

        if (recorders.Length > 0)
            AppendSpikeBreakdown(sb, median);
        return sb.ToString();
    }

    private void AppendSpikeBreakdown(StringBuilder sb, float median)
    {
        int markers = recorders.Length;
        float threshold = Mathf.Max(median * 2f, 10f);
        var spikes = new List<int>();
        var spikeAvg = new double[markers];
        var normalAvg = new double[markers];
        int normalCount = 0;
        for (int f = 0; f < count; f++)
        {
            bool spike = frameMs[f] > threshold;
            if (spike)
                spikes.Add(f);
            else
                normalCount++;
            double[] target = spike ? spikeAvg : normalAvg;
            for (int m = 0; m < markers; m++)
                target[m] += markerMs[f * markers + m];
        }

        sb.AppendLine();
        sb.AppendLine($"spike frames (> {threshold:0.0} ms): {spikes.Count}");
        if (spikes.Count == 0)
            return;

        // Which markers explain the extra time: avg in spike frames minus avg in normal frames.
        var order = new List<int>();
        for (int m = 0; m < markers; m++)
        {
            spikeAvg[m] /= spikes.Count;
            normalAvg[m] /= Math.Max(1, normalCount);
            order.Add(m);
        }
        order.Sort((a, b) => (spikeAvg[b] - normalAvg[b]).CompareTo(spikeAvg[a] - normalAvg[a]));
        sb.AppendLine("marker: avg in spike frames | avg in normal frames (ms)");
        for (int i = 0; i < Math.Min(15, order.Count); i++)
        {
            int m = order[i];
            sb.AppendLine($"  {recorderNames[m]}: {spikeAvg[m]:0.00} | {normalAvg[m]:0.00}");
        }

        spikes.Sort((a, b) => frameMs[b].CompareTo(frameMs[a]));
        sb.AppendLine("worst spike frames (markers >= 0.5 ms):");
        var parts = new List<(float ms, string name)>();
        for (int i = 0; i < Math.Min(20, spikes.Count); i++)
        {
            int f = spikes[i];
            parts.Clear();
            for (int m = 0; m < markers; m++)
            {
                float ms = markerMs[f * markers + m];
                if (ms >= 0.5f)
                    parts.Add((ms, recorderNames[m]));
            }
            parts.Sort((a, b) => b.ms.CompareTo(a.ms));
            sb.Append($"  #{f} {frameMs[f]:0.0} ms:");
            foreach (var p in parts)
                sb.Append($" {p.name}={p.ms:0.0}");
            sb.AppendLine();
        }
    }
}
