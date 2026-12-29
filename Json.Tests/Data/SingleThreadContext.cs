using System;
using System.Collections.Concurrent;
using System.Threading;
using System.Threading.Tasks;

namespace Json.Tests.Data;

public class SingleThreadContext : SynchronizationContext {
    readonly BlockingCollection<(SendOrPostCallback, object)> queue = new();

    public int Continuations { get; private set; }

    public override void Post(SendOrPostCallback callback, object state) {
        queue.Add((callback, state));
    }

    public void Run(Func<Task> work) {
        SetSynchronizationContext(this);
        Task task = work();
        task.ContinueWith(_ => queue.CompleteAdding(), TaskScheduler.Default);
        foreach ((SendOrPostCallback callback, object state) in queue.GetConsumingEnumerable()) {
            ++Continuations;
            callback(state);
        }

        task.GetAwaiter().GetResult();
    }
}
