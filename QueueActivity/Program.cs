namespace QueueActivity
{
    using System;
    using System.Collections.Generic;
    using System.Threading;
    using System.Threading.Tasks;

    namespace CallerQueueSimulation
    {
        class Program
        {
            static void Main(string[] args)
            {
                CallCenter callCenter = new CallCenter(2); // 2 consultants

                // Enqueue 10 callers
                for (int i = 1; i <= 10; i++)
                {
                    callCenter.AddCaller(new Caller($"Caller-{i}"));
                    Thread.Sleep(300); // Simulate delay between calls
                }

                // Start consultants
                callCenter.Start();

                // Wait until all callers are processed
                callCenter.WaitUntilDone();

                Console.WriteLine("All callers have been handled. Press Enter to exit.");
                Console.ReadLine();
            }
        }

        public class Caller
        {
            public string Name { get; }

            public Caller(string name)
            {
                Name = name;
            }
        }

        public class Consultant
        {
            private readonly int _id;

            public Consultant(int id)
            {
                _id = id;
            }

            public void HandleCall(Caller caller)
            {
                Console.WriteLine($"[Consultant {_id}] Started call with {caller.Name}");
                Thread.Sleep(new Random().Next(1000, 2000)); // Simulate call time
                Console.WriteLine($"[Consultant {_id}] Finished call with {caller.Name}");
            }
        }

        public class CallCenter
        {
            private readonly Queue<Caller> _callQueue = new Queue<Caller>();
            private readonly object _queueLock = new object();
            private readonly List<Task> _consultantTasks = new List<Task>();
            private readonly int _consultantCount;
            private int _totalCallers = 0;
            private int _processedCallers = 0;
            private readonly AutoResetEvent _callerAdded = new AutoResetEvent(false);

            public CallCenter(int consultantCount)
            {
                _consultantCount = consultantCount;
            }

            public void AddCaller(Caller caller)
            {
                lock (_queueLock)
                {
                    _callQueue.Enqueue(caller);
                    _totalCallers++;
                    Console.WriteLine($"{caller.Name} added to the queue.");
                }

                _callerAdded.Set(); // Notify waiting consultants
            }

            public void Start()
            {
                for (int i = 1; i <= _consultantCount; i++)
                {
                    int consultantId = i;
                    Task task = Task.Run(() => ConsultantLoop(consultantId));
                    _consultantTasks.Add(task);
                }
            }

            private void ConsultantLoop(int consultantId)
            {
                Consultant consultant = new Consultant(consultantId);

                while (true)
                {
                    Caller caller = null;

                    lock (_queueLock)
                    {
                        if (_callQueue.Count > 0)
                        {
                            caller = _callQueue.Dequeue();
                        }
                        else if (_processedCallers >= _totalCallers)
                        {
                            // All callers have been handled
                            break;
                        }
                    }

                    if (caller != null)
                    {
                        consultant.HandleCall(caller);
                        Interlocked.Increment(ref _processedCallers);
                    }
                    else
                    {
                        // Wait for a new caller to be added
                        _callerAdded.WaitOne(500);
                    }
                }
            }

            public void WaitUntilDone()
            {
                Task.WaitAll(_consultantTasks.ToArray());
            }
        }
    }

}
