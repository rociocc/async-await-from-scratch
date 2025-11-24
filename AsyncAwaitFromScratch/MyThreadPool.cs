using System.Collections.Concurrent;

namespace AsyncAwaitFromScratch;

static class MyThreadPool
{
    private static readonly BlockingCollection<(Action, ExecutionContext?)> s_workItems = new();
    
    public static void QueueUserWorkItem(Action action) => s_workItems.Add((action, ExecutionContext.Capture()));

    static MyThreadPool()
    {
        for (var i = 0; i < Environment.ProcessorCount; i++)
        {
            new Thread(() =>
            {
                while (true)
                {
                    (Action workItem, ExecutionContext? context) = s_workItems.Take();
                    if (context is null)
                    {
                        workItem();
                    }
                    else
                    {
                        // Invoke the delegate, (which is gonna invoke the workItem), setting the passed context as the current context (restores the passed context)
                        // after the execution is finished, the context restored is removed 
                        // The delegate is the method to be run in that context. In this scenario, the delegate is like an Action(object), and that object is the state parameter
                        // Below line creates a Closure, so it's less efficient than the one we left
                        // ExecutionContext.Run(context, delegate { workItem(); }, null);
                        
                        ExecutionContext.Run(context, static (object? state) => ((Action)state!).Invoke(), workItem);
                    }
                } 
            })
            { IsBackground = true }.Start();
        }
    }
}