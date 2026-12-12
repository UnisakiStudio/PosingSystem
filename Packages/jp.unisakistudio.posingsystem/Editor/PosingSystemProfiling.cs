using System;
using UnityEngine.Profiling;

namespace jp.unisakistudio.posingsystemeditor
{
    // Named samples for Unity's Profiler around the slow phases of a prebuild. They cost nothing
    // measurable while the Profiler is not recording and make a regression visible without a
    // deep profile (which runs out of memory on a full prebuild).
    internal static class PosingSystemProfiling
    {
        // Optional timing hook for repeatable Editor benchmarks. No timer or logging
        // is needed during ordinary use. Durations include nested samples.
        internal static Action<string, double> Timed { get; set; }

        internal readonly struct Scope : IDisposable
        {
            private readonly string name;
            private readonly long start;
            private readonly Action<string, double> observer;
            internal Scope(string name)
            {
                this.name = name;
                observer = Timed;
                start = observer == null ? 0 : System.Diagnostics.Stopwatch.GetTimestamp();
            }
            public void Dispose()
            {
                Profiler.EndSample();
                if (observer != null)
                    observer(name, (System.Diagnostics.Stopwatch.GetTimestamp() - start) *
                        1000.0 / System.Diagnostics.Stopwatch.Frequency);
            }
        }

        internal static Scope Sample(string name)
        {
            Profiler.BeginSample(name);
            return new Scope(name);
        }
    }
}
