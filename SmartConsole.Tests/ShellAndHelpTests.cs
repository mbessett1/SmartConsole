using System;
using System.Linq;
using System.Threading.Tasks;
using Bessett.SmartConsole.Tasks;
using Xunit;

namespace Bessett.SmartConsole.Tests
{
    [Collection(ConsoleCollection.Name)]
    public class ShellTests
    {
        public ShellTests() => TestTasks.Register();

        private static (TaskResult result, string output) RunShell(string input, SmartConsoleOptions options = null)
        {
            using (var console = new ConsoleCapture(input))
            {
                var result = ConsoleProgram.StartShell(options ?? new SmartConsoleOptions { Prompt = () => "T> " });
                return (result, console.Output);
            }
        }

        [Theory]
        [InlineData("exit\n")]
        [InlineData("quit\n")]
        [InlineData("q\n")]
        [InlineData("EXIT\n")]
        [InlineData("  Quit  \n")]
        public void ExitCommands_EndTheShell(string input)
        {
            var (result, _) = RunShell(input);

            Assert.True(result.IsSuccessful);
            Assert.Equal("exiting SmartConsole Shell", result.Message);
        }

        [Fact]
        public void EndOfInput_EndsTheShell_InsteadOfCrashing()
        {
            var (result, _) = RunShell("");

            Assert.True(result.IsSuccessful);
        }

        [Fact]
        public void Splash_AndPrompt_ComeFromOptions()
        {
            var options = new SmartConsoleOptions { Splash = () => Console.WriteLine("SPLASH!"), Prompt = () => "custom$ " };

            var (_, output) = RunShell("exit\n", options);

            Assert.StartsWith("SPLASH!\n", output);
            Assert.Contains("custom$ ", output);
        }

        [Fact]
        public void Prompt_IsShownOncePerLine()
        {
            var (_, output) = RunShell("\n\nexit\n");

            Assert.Equal(3, output.Split(new[] { "T> " }, StringSplitOptions.None).Length - 1);
        }

        [Fact]
        public void RunsTasks_AndPrintsResultCodeAndMessage()
        {
            var (_, output) = RunShell("cmod -Name Leia\nexit\n");

            Assert.Contains("[7]:\nLeia|0|False|blue", output);
        }

        [Fact]
        public void EmptyResultMessage_PrintsNothingExtra()
        {
            var (_, output) = RunShell("CompatLegacy x\nexit\n");

            Assert.DoesNotContain("[0]:", output);
        }

        [Fact]
        public void TaskException_IsReported_AndShellKeepsRunning()
        {
            var (result, output) = RunShell("CompatBoom\ncmod -Name after\nexit\n");

            Assert.Contains("An exception ocurred: kaboom", output);
            Assert.Contains("after|0|False|blue", output);
            Assert.True(result.IsSuccessful);
        }

        [Fact]
        public void UnknownTask_IsReported_AndShellKeepsRunning()
        {
            var (_, output) = RunShell("nope\nexit\n");

            Assert.Contains("ERROR: Could not start [nope]", output);
        }

        [Theory]
        [InlineData("help")]
        [InlineData("?")]
        [InlineData("HELP")]
        public void Help_ShowsShellUsage_WithoutTheObsoleteNag(string command)
        {
            var (_, output) = RunShell(command + "\nexit\n");

            Assert.Contains("SHELL Usage: <Task Name> [task options]", output);
            Assert.Contains("Tasks Available:", output);
            Assert.DoesNotContain("Please use the StartTask override", output);
        }

        [Fact]
        public void DefaultShell_HasDefaultPrompt()
        {
            using (var console = new ConsoleCapture("exit\n"))
            {
                new Shell().StartTask();
                Assert.Contains("SC> ", console.Output);
                Assert.Contains("'exit', 'quit' or 'q' to quit", console.Output);
            }
        }

        [Fact]
        public void NullOptions_FallBackToDefaults()
        {
            using (var console = new ConsoleCapture("exit\n"))
            {
                new Shell(null).StartTask();
                Assert.Contains("SC> ", console.Output);
            }
        }

        [Fact]
        public async Task StartShellAsync_RunsAndExits()
        {
            using (var console = new ConsoleCapture("cmod -Name async\nexit\n"))
            {
                var result = await ConsoleProgram.StartShellAsync(new SmartConsoleOptions());

                Assert.True(result.IsSuccessful);
                Assert.Contains("async|0|False|blue", console.Output);
            }
        }

        [Fact]
        public void SmartConsoleOptions_Defaults()
        {
            var options = new SmartConsoleOptions();

            Assert.Equal("SC> ", options.Prompt());
            options.Splash();      // no-op, must not throw
            Assert.NotNull(options.LogText);
        }
    }

    [Collection(ConsoleCollection.Name)]
    public class HelpTests
    {
        public HelpTests() => TestTasks.Register();

        private static string Help(string command)
        {
            using (var console = new ConsoleCapture())
            {
                var result = ConsoleProgram.StartTask(command);
                Assert.True(result.IsSuccessful);
                Assert.Equal("", result.Message);
                return console.Output;
            }
        }

        [Fact]
        public void GenericHelp_ListsTasksAlphabetically()
        {
            var output = Help("help");

            var listed = output.Split('\n')
                .Where(l => l.StartsWith("  ") && !l.StartsWith("    ") && l.TrimEnd().EndsWith(":"))
                .Select(l => l.Trim().TrimEnd(':'))
                .ToList();

            Assert.Contains("Help", listed);
            Assert.Equal(listed.OrderBy(n => n, StringComparer.OrdinalIgnoreCase).ToList(), listed);
        }

        [Fact]
        public void GenericHelp_HidesNoHelpTasks()
        {
            Assert.DoesNotContain("CompatHidden", Help("help"));
        }

        [Fact]
        public void GenericHelp_ShowsTaskDescriptions()
        {
            var output = Help("help");

            Assert.Contains("Command Shell", output);
            Assert.Contains("SmartConsole Help", output);
        }

        [Fact]
        public void TaskHelp_ShowsTheNamedTask()
        {
            var output = Help("help cmod");

            Assert.Contains("Task: ", output);
            Assert.Contains("Modern task", output);
        }

        [Fact]
        public void UsageText_CanBeOverridden()
        {
            Assert.Contains("MY USAGE", Help("help -UsageText \"MY USAGE\""));
        }

        [Fact]
        public void HelpForUnknownTask_FallsBackToGenericHelp()
        {
            Assert.Contains("Tasks Available:", Help("help nosuchtask"));
        }
    }

    [Collection(ConsoleCollection.Name)]
    public class AsyncTests
    {
        public AsyncTests() => TestTasks.Register();

        [Fact]
        public async Task ConsoleProgram_StartTaskAsync_ReturnsTheTaskResult()
        {
            using (new ConsoleCapture())
            {
                var result = await ConsoleProgram.StartTaskAsync("CompatAsync");

                Assert.Equal("async-ok", result.Message);
                Assert.Equal(3, result.ResultCode);
            }
        }

        [Fact]
        public async Task ConsoleTask_StartTaskAsync_WrapsStartTask()
        {
            var result = await new CompatAsync().StartTaskAsync();

            Assert.Equal("async-ok", result.Message);
        }

        [Fact]
        public async Task ConsoleTask_StartTaskAsync_RunsTheGivenDelegate()
        {
            var result = await new CompatAsync().StartTaskAsync(() => TaskResult.Failed("custom", 9));

            Assert.False(result.IsSuccessful);
            Assert.Equal(9, result.ResultCode);
        }

        [Fact]
        public async Task LegacyTask_StartTaskAsync_CallsStart()
        {
            CompatLegacy.LastRun = null;
            var task = new CompatLegacy { Arguments = new[] { "CompatLegacy", "async" } };

            var result = await task.StartTaskAsync();

            Assert.True(result.IsSuccessful);
            Assert.Equal("legacy:async", CompatLegacy.LastRun);
        }
    }
}
