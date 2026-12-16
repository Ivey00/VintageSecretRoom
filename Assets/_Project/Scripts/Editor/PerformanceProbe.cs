using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using UnityEditor;
using UnityEngine;
namespace VintageSecretRoom.Editor
{
    public static class PerformanceProbe
    {
        static readonly List<Sample> samples = new List<Sample>();
        static readonly FrameTiming[] timing = new FrameTiming[1];
        static double start, duration;
        static int lastFrame;
        static string label;
        public static string Status { get; private set; } = "Idle";
        public static void Start(string name, double seconds = 8)
        {
            if (!EditorApplication.isPlaying) throw new InvalidOperationException("Play mode required.");
            EditorApplication.update -= Tick; samples.Clear(); label = name; duration = Math.Max(4, Math.Min(seconds, 12)); start = EditorApplication.timeSinceStartup; lastFrame = -1; Status = "Sampling " + label; EditorApplication.update += Tick;
        }
        static void Tick()
        {
            if (!EditorApplication.isPlaying || EditorApplication.timeSinceStartup - start > duration + 2) { Finish(); return; }
            if (Time.frameCount == lastFrame) return; lastFrame = Time.frameCount;
            FrameTimingManager.CaptureFrameTimings();
            if (EditorApplication.timeSinceStartup - start < 2) return;
            bool available = FrameTimingManager.GetLatestTimings(1, timing) > 0;
            samples.Add(new Sample { deltaMs = Time.unscaledDeltaTime * 1000, cpuMs = available ? timing[0].cpuFrameTime : 0, mainMs = available ? timing[0].cpuMainThreadFrameTime : 0, renderMs = available ? timing[0].cpuRenderThreadFrameTime : 0, waitMs = available ? timing[0].cpuMainThreadPresentWaitTime : 0, gpuMs = available ? timing[0].gpuFrameTime : 0, gcBytes = GC.GetTotalMemory(false), batches = UnityStats.drawCalls, triangles = UnityStats.triangles });
        }
        static void Finish()
        {
            EditorApplication.update -= Tick;
            var frames = samples.Select(s => s.deltaMs).OrderBy(v => v).ToArray();
            var gpu = samples.Where(s => s.gpuMs > 0).Select(s => s.gpuMs).ToArray();
            var report = new { label, samples = samples.Count, note = "Short Editor Play-mode sample. Includes Editor overhead; GPU zero means unavailable, not zero GPU cost. Not a standalone benchmark.", resolution = Screen.width + "x" + Screen.height, api = SystemInfo.graphicsDeviceType.ToString(), quality = QualitySettings.names[QualitySettings.GetQualityLevel()], averageFrameMs = frames.Length == 0 ? 0 : frames.Average(), medianFrameMs = frames.Length == 0 ? 0 : frames[frames.Length / 2], p95FrameMs = frames.Length == 0 ? 0 : frames[Math.Min(frames.Length - 1, (int)(frames.Length * .95))], averageFps = frames.Length == 0 ? 0 : 1000 / frames.Average(), gpuSamples = samples.Count(s => s.gpuMs > 0), raw = samples };
            Directory.CreateDirectory("Captures/Performance"); File.WriteAllText("Captures/Performance/" + label + ".json", Newtonsoft.Json.JsonConvert.SerializeObject(report, Newtonsoft.Json.Formatting.Indented)); Status = "Complete " + label;
            File.WriteAllText("Captures/Performance/" + label + "-gpu.json", Newtonsoft.Json.JsonConvert.SerializeObject(new { validSamples = gpu.Length, averageGpuMs = gpu.Length == 0 ? 0 : gpu.Average(), note = "Unavailable zero readings excluded." }, Newtonsoft.Json.Formatting.Indented));
        }
        sealed class Sample { public double deltaMs, cpuMs, mainMs, renderMs, waitMs, gpuMs; public long gcBytes; public int batches, triangles; }
    }
}
