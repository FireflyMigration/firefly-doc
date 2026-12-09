using System;

namespace Firefly.Box.Engine
{
    interface Timer
    {
        void Reset();
        bool Elapsed();
        int RemainingMilliseconds();
    }
    class TimerClass : Timer
    {
        int _milliseconds;
        long _resetTime;
        System.Diagnostics.Stopwatch _stopwatch;
        public TimerClass(int milliseconds)
        {
            _milliseconds = milliseconds;
            _stopwatch = System.Diagnostics.Stopwatch.StartNew();
        }

        public void Reset()
        {
            _stopwatch.Reset();
            _stopwatch.Start();
        }

        public bool Elapsed()
        {
            return _stopwatch.ElapsedMilliseconds >= _milliseconds;
        }

        public int RemainingMilliseconds()
        {
            return (int)System.Math.Max(0,
                _milliseconds - (_stopwatch.ElapsedMilliseconds));
        }
    }
}
