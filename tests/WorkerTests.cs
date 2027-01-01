using System;
using System.Collections.Generic;
using System.Threading;

namespace CS1ProceduralObjects.Testing
{
    /// <summary>What is done on a thread of its own while the game goes on.</summary>
    internal static class WorkerTests
    {
        private static void Check(bool ok, string name) { Tests.Check(ok, name); }

        public static void Run()
        {
            List<string> done = new List<string>(), wrong = new List<string>();
            Worker w = new Worker("Test", delegate(string s) { lock (wrong) wrong.Add(s); });
            using (ManualResetEvent began = new ManualResetEvent(false), go = new ManualResetEvent(false), end = new ManualResetEvent(false))
            {
                int here = Thread.CurrentThread.ManagedThreadId, there = here;
                w.Do(delegate
                {
                    there = Thread.CurrentThread.ManagedThreadId;
                    began.Set();
                    go.WaitOne();
                    done.Add("first");
                });
                Check(began.WaitOne(5000) && there != here, "it is done on another thread");
                w.Do(delegate { done.Add("last"); end.Set(); });
                w.Do(delegate { throw new InvalidOperationException("broken"); });
                w.Do(delegate { done.Add("newest"); });
                go.Set();
                Check(end.WaitOne(5000) && string.Join(",", done.ToArray()) == "first,newest,last", "the newest comes first: " + string.Join(",", done.ToArray()));
                Check(wrong.Count == 1 && wrong[0].Contains("Test") && wrong[0].Contains("broken"), "something that fails is told, and the rest is still done");
            }
            // The thread has nothing to do and goes away. A new one comes with the next job.
            Thread.Sleep(50);
            using (ManualResetEvent began = new ManualResetEvent(false), go = new ManualResetEvent(false))
            {
                done.Clear();
                w.Do(delegate { began.Set(); go.WaitOne(); });
                Check(began.WaitOne(5000), "it goes on after a pause");
                w.Do(delegate { done.Add("forgotten"); });
                w.Forget();
                w.Do(delegate { done.Add("closed"); });
                w.Close();
                w.Do(delegate { done.Add("too late"); });
                go.Set();
                Thread.Sleep(100);
                Check(done.Count == 0, "what was forgotten or came after the end is not done: " + string.Join(",", done.ToArray()));
            }
            // From many threads at once
            int count = 0;
            Worker busy = new Worker("Busy", delegate { });
            Thread[] all = new Thread[4];
            for (int i = 0; i < all.Length; i++) (all[i] = new Thread(delegate() { for (int k = 0; k < 500; k++) busy.Do(delegate { Interlocked.Increment(ref count); }); })).Start();
            foreach (Thread t in all) t.Join();
            for (int i = 0; i < 500 && count < 2000; i++) Thread.Sleep(10);
            Check(count == 2000, "nothing is lost when many give it something to do: " + count);
        }
    }
}
