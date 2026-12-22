using System;
using System.Diagnostics;
using System.Threading;
using System.Windows.Forms;

namespace SaatClock
{
    /// <summary>
    /// Paces animation frames. A WinForms Timer only fires on the ~15.6 ms system tick, so a
    /// "16 ms" timer really runs at about 32 fps. This scheduler uses a high-resolution wait on a
    /// helper thread and only *signals* the UI thread; all drawing stays on the UI thread. If the
    /// UI thread is still busy with the previous frame the signal is skipped instead of queued,
    /// so a slow frame can never build up a backlog. While idle the thread sleeps on an event and
    /// uses no CPU.
    /// </summary>
    internal sealed class FrameScheduler : IDisposable
    {
        private readonly SynchronizationContext context;
        private readonly Thread thread;
        private readonly ManualResetEventSlim gate = new ManualResetEventSlim(false);
        private readonly SendOrPostCallback callback;
        private long intervalTicks = Stopwatch.Frequency / 60;
        private int pending;
        private volatile bool disposed;

        public event EventHandler Frame;

        public FrameScheduler()
        {
            if (SynchronizationContext.Current == null)
                SynchronizationContext.SetSynchronizationContext(new WindowsFormsSynchronizationContext());
            context = SynchronizationContext.Current;
            callback = OnFrameOnUiThread;

            thread = new Thread(Loop);
            thread.IsBackground = true;
            thread.Name = "SaatClock frame pacing";
            thread.Priority = ThreadPriority.AboveNormal;
            thread.Start();
        }

        public bool IsRunning
        {
            get { return gate.IsSet; }
        }

        public void Start(int framesPerSecond)
        {
            if (disposed) return;
            if (framesPerSecond < 1) framesPerSecond = 1;
            Interlocked.Exchange(ref intervalTicks, Stopwatch.Frequency / framesPerSecond);
            if (!gate.IsSet) gate.Set();
        }

        public void Stop()
        {
            if (!disposed) gate.Reset();
        }

        private void Loop()
        {
            while (!disposed)
            {
                try { gate.Wait(); }
                catch (ObjectDisposedException) { return; }
                if (disposed) return;

                bool timerResolutionAcquired = NativeMethods.BeginHighResolutionTimer();
                try
                {
                    long next = Stopwatch.GetTimestamp();
                    while (gate.IsSet && !disposed)
                    {
                        long interval = Interlocked.Read(ref intervalTicks);
                        next += interval;

                        long now = Stopwatch.GetTimestamp();
                        while (now < next && gate.IsSet && !disposed)
                        {
                            long remainingMs = (next - now) * 1000L / Stopwatch.Frequency;
                            if (remainingMs >= 1) Thread.Sleep(1);
                            else Thread.Yield();
                            now = Stopwatch.GetTimestamp();
                        }

                        if (now - next > interval * 3) next = now;   // far behind: do not "catch up"
                        PostFrame();
                    }
                }
                finally
                {
                    NativeMethods.EndHighResolutionTimer(timerResolutionAcquired);
                }
            }
        }

        private void PostFrame()
        {
            if (Interlocked.Exchange(ref pending, 1) != 0) return;   // previous frame still in flight
            try
            {
                context.Post(callback, null);
            }
            catch
            {
                Interlocked.Exchange(ref pending, 0);
            }
        }

        private void OnFrameOnUiThread(object state)
        {
            try
            {
                if (disposed) return;
                EventHandler handler = Frame;
                if (handler != null) handler(this, EventArgs.Empty);
            }
            finally
            {
                Interlocked.Exchange(ref pending, 0);
            }
        }

        public void Dispose()
        {
            if (disposed) return;
            disposed = true;
            Frame = null;
            try { gate.Set(); } catch (ObjectDisposedException) { }
            if (thread.IsAlive && Thread.CurrentThread != thread)
                thread.Join(400);
            gate.Dispose();
        }
    }
}
