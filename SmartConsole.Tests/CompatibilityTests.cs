using System;
using System.Collections.Generic;
using System.Linq;
using System.Reflection;
using Bessett.SmartConsole.Text;
using Xunit;

namespace Bessett.SmartConsole.Tests
{
    /// <summary>
    /// Behavior a consumer of the published 3.1.0 package depends on. This file uses only the
    /// 3.1.0 public API, so it also compiles and passes against master (the 3.1.0 code).
    /// </summary>
    [Collection(ConsoleCollection.Name)]
    public class CompatibilityTests
    {
        public CompatibilityTests() => TestTasks.Register();

        private static TaskResult Run(string command, out string output)
        {
            using (var console = new ConsoleCapture())
            {
                var result = ConsoleProgram.StartTask(command);
                output = console.Output;
                return result;
            }
        }

        // ---- task execution -------------------------------------------------------------------

        [Fact]
        public void LegacyStartOverride_StillRuns_AndReportsSuccessWithEmptyMessage()
        {
            CompatLegacy.LastRun = null;

            var result = Run("CompatLegacy Mark", out _);

            Assert.Equal("legacy:Mark", CompatLegacy.LastRun);
            Assert.True(result.IsSuccessful);
            Assert.Equal(0, result.ResultCode);
            Assert.Equal("", result.Message);
        }

        [Fact]
        public void LegacyStartOverride_ThatThrows_PropagatesTheException()
        {
            using (new ConsoleCapture())
            {
                var ex = Assert.Throws<InvalidOperationException>(() => ConsoleProgram.StartTask("CompatLegacyBoom"));
                Assert.Equal("legacy kaboom", ex.Message);
            }
        }

        [Fact]
        public void StartTaskOverride_ReceivesBoundArguments_ViaAlias()
        {
            var result = Run("cmod -Name \"Han Solo\" -Count 3 -Loud", out _);

            Assert.True(result.IsSuccessful);
            Assert.Equal(7, result.ResultCode);
            Assert.Equal("Han Solo|3|True|blue", result.Message);
        }

        [Fact]
        public void Alias_IsCaseInsensitive()
        {
            Assert.True(Run("CMOD -Name x", out _).IsSuccessful);
        }

        [Fact]
        public void Alias_ReplacesTheClassName()
        {
            // 3.x looks tasks up by alias only; the class name of an aliased task is not found
            var result = Run("CompatModern -Name x", out var output);

            Assert.False(result.IsSuccessful);
            Assert.Contains("Task Not found [CompatModern]", output);
        }

        [Fact]
        public void Complete_IsCalledAfterStartTask()
        {
            var before = CompatModern.Completed;
            Run("cmod -Name x", out _);
            Assert.Equal(before + 1, CompatModern.Completed);
        }

        [Fact]
        public void SuccessfulTask_PrintsElapsedTime()
        {
            Run("cmod -Name x", out var output);
            Assert.Contains("Completed in ", output);
        }

        [Fact]
        public void UnknownTask_FailsWithCouldNotStartMessage()
        {
            var result = Run("NoSuchTask", out var output);

            Assert.False(result.IsSuccessful);
            Assert.Equal("ERROR: Could not start [NoSuchTask]\n", result.Message);
            Assert.Contains("Task Not found [NoSuchTask]", output);
        }

        [Fact]
        public void ThrowingStartTask_PropagatesTheException()
        {
            using (new ConsoleCapture())
            {
                var ex = Assert.Throws<InvalidOperationException>(() => ConsoleProgram.StartTask("CompatBoom"));
                Assert.Equal("kaboom", ex.Message);
            }
        }

        [Fact]
        public void ConfirmStartFalse_DoesNotRunTheTask()
        {
            CompatNeedsConfirm.Ran = false;

            var result = Run("CompatNeedsConfirm", out _);

            Assert.False(result.IsSuccessful);
            Assert.Equal(1, result.ResultCode);
            Assert.False(CompatNeedsConfirm.Ran);
        }

        [Fact]
        public void NoHelpTask_CanStillBeRun()
        {
            Assert.Equal("hidden ran", Run("CompatHidden", out _).Message);
        }

        [Fact]
        public void TaskLibrary_ListsBuiltInAndRegisteredTasks()
        {
            var names = TaskLibrary.AllTasks.Select(t => t.Name).ToList();

            foreach (var expected in new[] { "Help", "Shell", "GetPackages", "RunPackage", "CompatLegacy", "CompatModern" })
                Assert.Contains(expected, names);
        }

        // ---- TaskResult ----------------------------------------------------------------------

        [Fact]
        public void TaskResult_Factories()
        {
            var complete = TaskResult.Complete("done", 2);
            Assert.True(complete.IsSuccessful);
            Assert.Equal(2, complete.ResultCode);
            Assert.Equal("done", complete.Message);

            var failed = TaskResult.Failed("bad", 3);
            Assert.False(failed.IsSuccessful);
            Assert.Equal(3, failed.ResultCode);
            Assert.Equal("bad", failed.Message);

            var ex = new InvalidOperationException("e");
            var exception = TaskResult.Exception(ex);
            Assert.False(exception.IsSuccessful);
            Assert.Equal(ex.HResult, exception.ResultCode);
            Assert.Equal("e", exception.Message);

            Assert.True(TaskResult.Complete().IsSuccessful);
            Assert.Equal("", TaskResult.Complete().Message);
        }

        // ---- TextTable defaults --------------------------------------------------------------

        [Fact]
        public void TextTable_LongValues_AreTruncatedNotWrapped()
        {
            var rows = new List<string[]> { new[] { "Millennium Falcon", "34.75" } };

            var text = new TextTable().AddColumn("Ship", 8).AddColumn("LOA", 6, AlignmentType.Right).Render(rows, false);

            Assert.Equal("Millenni  34.75 " + Environment.NewLine, text);
        }

        [Fact]
        public void TextTable_Objects_AutoColumns_SizedToContent()
        {
            var ships = new[] { new Ship { Name = "X-Wing", Loa = 12 }, new Ship { Name = "Star Destroyer", Loa = 1600 } };

            var lines = new TextTable().RenderRows(ships, false).ToList();

            Assert.Equal(new[] { "X-Wing          12    ", "Star Destroyer  1600  " }, lines);
        }

        [Fact]
        public void TextTable_Objects_ExplicitColumns_MapByPosition()
        {
            var ships = new[] { new Ship { Name = "Star Destroyer", Loa = 1600 } };

            var lines = new TextTable().AddColumn("Vessel", 6).AddColumn("Len", 5, AlignmentType.Center)
                .RenderRows(ships, false).ToList();

            Assert.Equal(new[] { "Star D 1600  " }, lines);
        }

        [Fact]
        public void TextTable_EmptyObjectList_RendersNothing()
        {
            Assert.Equal("", new TextTable().Render(new List<Ship>()));
        }

        [Fact]
        public void TextTable_Render_KeepsThe31BinarySignature()
        {
            // assemblies compiled against 3.1.0 bind to exactly this signature
            var method = typeof(TextTable).GetMethod("Render", new[] { typeof(IEnumerable<string[]>), typeof(bool) });

            Assert.NotNull(method);
            Assert.Equal(typeof(string), method.ReturnType);
        }

        public class Ship
        {
            public string Name { get; set; }
            public int Loa { get; set; }
        }
    }
}
