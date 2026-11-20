using System;
using System.Collections.Generic;
using HexStrategy.Core.Interfaces;

namespace HexStrategy.Tests.EditMode.Fakes
{
    public sealed class FakeRandomProvider : IRandomProvider
    {
        private readonly Queue<int> _queuedInts = new Queue<int>();
        private readonly Queue<double> _queuedDoubles = new Queue<double>();
        private int _nextIntCalls;
        private int _nextDoubleCalls;

        public int NextIntCalls => _nextIntCalls;
        public int NextDoubleCalls => _nextDoubleCalls;

        public void EnqueueInt(params int[] values)
        {
            for (int i = 0; i < values.Length; i++)
            {
                _queuedInts.Enqueue(values[i]);
            }
        }

        public void EnqueueDouble(params double[] values)
        {
            for (int i = 0; i < values.Length; i++)
            {
                _queuedDoubles.Enqueue(values[i]);
            }
        }

        public int NextInt(int minInclusive, int maxExclusive)
        {
            if (minInclusive >= maxExclusive)
            {
                throw new ArgumentOutOfRangeException(nameof(maxExclusive));
            }

            _nextIntCalls++;
            if (_queuedInts.Count > 0)
            {
                int val = _queuedInts.Dequeue();
                if (val < minInclusive || val >= maxExclusive)
                {
                    return minInclusive;
                }

                return val;
            }

            return minInclusive;
        }

        public double NextDouble()
        {
            _nextDoubleCalls++;
            return _queuedDoubles.Count > 0 ? _queuedDoubles.Dequeue() : 0.0;
        }
    }
}
