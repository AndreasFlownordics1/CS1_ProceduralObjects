using System;
using System.Collections.Generic;
using System.Threading;

namespace CS1ProceduralObjects
{
    /// <summary>Does things on a thread of its own while the game goes on. The newest comes first, because it is what the player looks at now.</summary>
    internal sealed class Worker
    {
        private readonly string _name;
        private readonly Action<string> _failed;
        private readonly List<Action> _jobs = new List<Action>();
        private Thread _thread;
        private bool _closed;

        /// <param name="name">For whoever looks at the threads of the game.</param>
        /// <param name="failed">Is told when something goes wrong. The rest is still done.</param>
        public Worker(string name, Action<string> failed)
        {
            _name = name;
            _failed = failed;
        }

        public void Do(Action job)
        {
            lock (_jobs)
            {
                if (_closed) return;
                _jobs.Add(job);
                if (_thread != null) return;
                _thread = new Thread(Work) { IsBackground = true, Priority = ThreadPriority.BelowNormal, Name = _name };
                _thread.Start();
            }
        }

        /// <summary>What has not been begun is forgotten.</summary>
        public void Forget() { lock (_jobs) _jobs.Clear(); }

        public void Close()
        {
            lock (_jobs)
            {
                _closed = true;
                _jobs.Clear();
            }
        }

        private void Work()
        {
            while (true)
            {
                Action job;
                lock (_jobs)
                {
                    if (_jobs.Count == 0) { _thread = null; return; }
                    job = _jobs[_jobs.Count - 1];
                    _jobs.RemoveAt(_jobs.Count - 1);
                }
                try { job(); }
                catch (Exception e) { _failed(_name + ": " + e); }
            }
        }
    }
}
