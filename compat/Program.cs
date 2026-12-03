// A 3.x-style consumer written only against the published 3.1.0 API.
// compat/check.sh builds it against the 3.1.0 package, then runs that same binary
// with this repo's SmartConsole.dll swapped in, and diffs the output.
using System;
using System.Collections.Generic;
using System.Linq;
using Bessett.SmartConsole;
using Bessett.SmartConsole.Text;

namespace Consumer
{
    [NoConfirmation, TaskHelp("Legacy task using Start()")]
    public class Legacy : ConsoleTask
    {
        public static string Ran;
        [DefaultArgument] public string Who { get; set; }
        public override void Start() { Ran = "legacy:" + Who; Console.WriteLine("LEGACY " + Who); }
    }

    [NoConfirmation, TaskAlias("mod"), TaskHelp("Modern task")]
    public class Modern : ConsoleTask
    {
        [RequiredArgument] public string Name { get; set; }
        public int Count { get; set; }
        public bool Loud { get; set; }
        [DefaultValue("blue")] public string Color { get; set; }
        public override TaskResult StartTask() => TaskResult.Complete($"{Name}|{Count}|{Loud}|{Color}", 7);
    }

    [NoConfirmation]
    public class Boom : ConsoleTask
    {
        public override TaskResult StartTask() => throw new InvalidOperationException("kaboom");
    }

    public class Ship { public string Name { get; set; } public int Loa { get; set; } }

    public static class Program
    {
        static void Show(string label, TaskResult r) =>
            Console.WriteLine($"{label}: ok={r.IsSuccessful} code={r.ResultCode} msg=[{r.Message?.Trim()}]");

        static void Section(string name, Action a)
        {
            Console.WriteLine("### " + name);
            try { a(); } catch (Exception ex) { Console.WriteLine($"EXCEPTION {ex.GetType().Name}: {ex.Message}"); }
        }

        public static int Main()
        {
            Section("legacy Start()", () => { Show("legacy", ConsoleProgram.StartTask("Legacy Mark")); Console.WriteLine("ran=" + Legacy.Ran); });
            Section("modern args", () => Show("modern", ConsoleProgram.StartTask("Modern -Name \"Han Solo\" -Count 3 -Loud")));
            Section("alias", () => Show("alias", ConsoleProgram.StartTask("mod -Name x")));
            Section("missing required", () => Show("missing", ConsoleProgram.StartTask("Modern")));
            Section("unknown task", () => Show("unknown", ConsoleProgram.StartTask("NoSuchTask")));
            Section("throwing task", () => Show("boom", ConsoleProgram.StartTask("Boom")));
            Section("TaskResult", () => { Show("complete", TaskResult.Complete("done", 2)); Show("failed", TaskResult.Failed("bad", 3)); Show("exc", TaskResult.Exception(new Exception("e"))); });
            Section("AllTasks", () => Console.WriteLine(string.Join(",", TaskLibrary.AllTasks.Select(t => t.Name).OrderBy(n => n))));

            var rows = new List<string[]> { new[] { "X-Wing", "12.5" }, new[] { "TIE", "" }, new[] { "Millennium Falcon", "34.75" } };
            Section("TextTable.Render string[]", () => Console.Write(new TextTable().AddColumn("Ship", 8).AddColumn("LOA", 6, AlignmentType.Right).Render(rows)));
            Section("TextTable.Render string[] noheader", () => Console.Write(new TextTable().AddColumn("Ship", 8).AddColumn("LOA", 6).Render(rows, false)));
            var ships = new List<Ship> { new Ship { Name = "X-Wing", Loa = 12 }, new Ship { Name = "Star Destroyer", Loa = 1600 } };
            Section("TextTable.Render objects auto", () => Console.Write(new TextTable().Render(ships)));
            Section("TextTable.Render objects explicit", () => Console.Write(new TextTable().AddColumn("Vessel", 6).AddColumn("Len", 5, AlignmentType.Center).Render(ships)));
            Section("TextTable.Render empty objects", () => Console.Write("[" + new TextTable().Render(new List<Ship>()) + "]\n"));
            Section("TextTable RowText/HeaderText", () => { var t = new TextTable().AddColumn("A", 3).AddColumn("B", 3, AlignmentType.Center); Console.Write(t.HeaderText()); Console.WriteLine("[" + t.RowText("abcdef", "x") + "]"); });
            return 0;
        }
    }
}
