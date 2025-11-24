namespace AsyncAwaitFromScratch;

public class MyTask
{
    // at its core, Task is a data structure that help us to do some operations on
    // a Task not only represents an operation but also allow us to interact with that operation.

    private bool _completed;
    private Exception? _exception;
    private Action? _continuation;
    private ExecutionContext? _context;
    
    public bool IsCompleted
    {
        // A Task object needs to be implicitly thread-safe
        // There will be multiple threads that are trying to access the same Task object
        // .net tries to make the synchronization as cheap as possible, doing it lock-free
        // locking is expensive
        get
        {
            // everybody get in the line behind this guy
            // Locking on this is a bad idea. Locking something in a class or method is an internal implementation detail, it is private
            // whereas this (the reference to the object) is public
            // it would be the same as having public lock object: 
            // public object myLock = new();
            // which would allow anyone to lock my object
            // If I use lock(this) I'm allowing anyone to have a lock on my class
            lock (this)
            {
                return  _completed;  
            }
        }
    }
    
    // to set the task as completed 
    public void SetResult() => Complete(null);
    
    // represents an operation that is failed
    public void SetException(Exception ex) => Complete(ex);

    private void Complete(Exception? ex)
    {
        lock (this)
        {
            if(_completed) throw new InvalidOperationException("Task is already completed");
            
            _completed = true;
            _exception = ex;

            if (_continuation is not null)
            {
                MyThreadPool.QueueUserWorkItem(delegate
                {
                    if (_context is null)
                    {
                        _continuation();
                    }
                    else
                    {
                        ExecutionContext.Run(_context, (object? state) => ((Action)state!).Invoke(), _continuation);
                    }
                });
            }
        } 
    }
    
    // In .net, the operations to set the result or the failed task are separated out onto a separate class called 
    // TaskCompletionSource. This is separated so the user cannot complete the Task whenever they want.
    // Only the compiler should be able to mark a Task as completed
    
    // Join or wait for the Task to complete, sinchronously blocking
    // This method is implemented in terms of continuations
    public void Wait()
    {
        // anytime I need to synchronously bock waiting for something, I need to use a synchronization primitive
        // synchronization primitive
        // The manual reset event is a thin wrapper around the kernel's primitive
        ManualResetEventSlim? mres = null;

        lock (this)
        {
            if (!_completed)
            {
                // anyone waiting for this ManualResetEventSlim will wake up when the task is completed
                mres = new ManualResetEventSlim(); 
                // Signals the event for the threads waiting on it to continue
                // Next line allows the event to be signaled when the task completes
                ContinueWith(mres.Set);
            }
        }
        // This line causes the current thread to be locked until the event is signaled, by calling Set
        mres?.Wait();

        if (_exception is not null)
        {
            // doing this will override the exception original information, like the stack trace, the Watson bucket ???
            // throw _exception;
            // Wrap the exception in a new exception, so the original information is preserved as the inner exception.
            // throw new Exception("Task failed", _exception);
            
            // In this scenario, just say throw does not work because we are not in the middle of an actual exception that we can throw.
            
            // A task could contain multiple tasks, and so multiple exceptions, so the proper exception to use to wrap the exceptions is AggregateException
            // throw new AggregateException(_exception);
            
            // However, when Task came out, also a new exception type was introduced, that allows to throw the exception but without overwriting the original information,
            // instead of that it appends the current stack trace everytime it is propagated across multiple Waits
            throw new TaskCanceledException("Task failed", _exception);
        }
    }
    
    // To not block I can give a Task a delegate to invoke when it completes
    public void ContinueWith(Action action)
    {
        lock (this)
        {
            if (_completed)
            {
                MyThreadPool.QueueUserWorkItem(action);
            }
            else
            {
                _continuation = action;
            }
        }
    }

    public static MyTask Run(Action action)
    {
       // 43' 
    }
    
}