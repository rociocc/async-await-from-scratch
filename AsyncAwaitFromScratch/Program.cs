
for (int i = 0; i < 1000; i++)
{
    int capturedValue = i;
    ThreadPool.QueueUserWorkItem(delegate
    {
        Console.WriteLine(capturedValue);
        Thread.Sleep(1000);
    });
}

Console.ReadLine();