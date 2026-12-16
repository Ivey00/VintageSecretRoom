#if UNITY_EDITOR
using System;
using System.IO;
using UnityEditor;

namespace VintageSecretRoom.Editor
{
    public static class PianoAudioGenerator
    {
        public static int Generate()
        {
            const string folder = "Assets/_Project/Audio/Piano";
            Directory.CreateDirectory(folder);
            for (int midi = 21; midi <= 108; midi++) Write(folder + "/Note_" + midi + ".wav", new[] { midi }, 1.9);
            Write(folder + "/Completion.wav", new[] { 60, 64, 67, 72 }, 1.8);
            AssetDatabase.Refresh();
            return 89;
        }
        static void Write(string path, int[] notes, double duration)
        {
            if (File.Exists(path)) return;
            const int rate = 44100;
            int frames = (int)(duration * rate);
            using (var writer = new BinaryWriter(File.Create(path)))
            {
                writer.Write(System.Text.Encoding.ASCII.GetBytes("RIFF")); writer.Write(36 + frames * 2);
                writer.Write(System.Text.Encoding.ASCII.GetBytes("WAVEfmt ")); writer.Write(16); writer.Write((short)1); writer.Write((short)1);
                writer.Write(rate); writer.Write(rate * 2); writer.Write((short)2); writer.Write((short)16);
                writer.Write(System.Text.Encoding.ASCII.GetBytes("data")); writer.Write(frames * 2);
                for (int i = 0; i < frames; i++)
                {
                    double t = i / (double)rate, sample = 0;
                    for (int n = 0; n < notes.Length; n++)
                    {
                        double time = t - n * .09; if (time < 0) continue;
                        double frequency = 440 * Math.Pow(2, (notes[n] - 69) / 12.0);
                        double tone = 0;
                        for (int partial = 1; partial <= 7; partial++)
                        {
                            double f = frequency * partial * Math.Sqrt(1 + .00008 * partial * partial);
                            if (f >= rate * .45) break;
                            tone += Math.Sin(2 * Math.PI * f * time) * Math.Exp(-time * (1.7 + partial * .65)) / Math.Pow(partial, 1.45);
                        }
                        tone += .12 * Math.Sin(2 * Math.PI * frequency * .9994 * time) * Math.Exp(-2.3 * time);
                        sample += tone * Math.Min(1, time / .006) * Math.Min(1, (duration - t) / .12) * .48 / notes.Length;
                    }
                    writer.Write((short)(Math.Max(-1, Math.Min(1, sample)) * 32760));
                }
            }
        }
    }
}
#endif
