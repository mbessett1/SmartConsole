using System;
using System.IO;
using System.Threading;
using Xunit;

namespace Bessett.SmartConsole.Tests
{
    /// <summary>
    /// Tests that redirect Console or run tasks through the TaskLibrary share global state,
    /// so they run one at a time in this collection.
    /// </summary>
    [CollectionDefinition(Name, DisableParallelization = true)]
    public class ConsoleCollection
    {
        public const string Name = "Console";
    }

    internal sealed class ConsoleCapture : IDisposable
    {
        private readonly TextReader _in = Console.In;
        private readonly TextWriter _out = Console.Out;
        private readonly StringWriter _writer = new StringWriter();

        public ConsoleCapture(string input = "")
        {
            Console.SetIn(new StringReader(input));
            Console.SetOut(_writer);
        }

        public string Output => _writer.ToString().Replace("\r\n", "\n");

        public void Dispose()
        {
            Console.SetIn(_in);
            Console.SetOut(_out);
        }
    }

    internal static class TestTasks
    {
        private static int _registered;

        /// <summary>Make the test assembly's ConsoleTask types visible to TaskLibrary exactly once.</summary>
        public static void Register()
        {
            if (Interlocked.Exchange(ref _registered, 1) == 0)
                TaskLibrary.RegisterAssembly(typeof(TestTasks).Assembly);
        }
    }

    // ---- tasks written the way a 3.x consumer writes them --------------------------------

    [NoConfirmation, TaskHelp("Legacy task that overrides Start()")]
    public class CompatLegacy : ConsoleTask
    {
        public static string LastRun;

        [DefaultArgument]
        public string Who { get; set; }

#pragma warning disable CS0672 // overriding the obsolete Start() is exactly what 3.x consumers do
        public override void Start() { LastRun = "legacy:" + Who; }
#pragma warning restore CS0672
    }

    [NoConfirmation, TaskAlias("cmod"), TaskHelp("Modern task", LongDescription = "Uses StartTask")]
    public class CompatModern : ConsoleTask
    {
        [ArgumentHelp("Who to greet", true, "Name is required")]
        public string Name { get; set; }

        public int Count { get; set; }
        public bool Loud { get; set; }

        [DefaultValue("blue")]
        public string Color { get; set; }

        public static int Completed;

        public override TaskResult StartTask() => TaskResult.Complete($"{Name}|{Count}|{Loud}|{Color}", 7);

        public override void Complete() { Completed++; }
    }

    [NoConfirmation]
    public class CompatBoom : ConsoleTask
    {
        public override TaskResult StartTask() => throw new InvalidOperationException("kaboom");
    }

    [NoConfirmation]
    public class CompatLegacyBoom : ConsoleTask
    {
#pragma warning disable CS0672
        public override void Start() => throw new InvalidOperationException("legacy kaboom");
#pragma warning restore CS0672
    }

    [NoConfirmation, NoHelp]
    public class CompatHidden : ConsoleTask
    {
        public override TaskResult StartTask() => TaskResult.Complete("hidden ran");
    }

    public class CompatNeedsConfirm : ConsoleTask
    {
        public static bool Ran;
        public override bool ConfirmStart() => false;
        public override TaskResult StartTask() { Ran = true; return TaskResult.Complete(); }
    }

    [NoConfirmation]
    public class CompatAsync : ConsoleTask
    {
        public override TaskResult StartTask() => TaskResult.Complete("async-ok", 3);
    }
}
