using System;
using System.Collections.Generic;
using System.Linq;
using Bessett.SmartConsole.Text;
using Xunit;

namespace Bessett.SmartConsole.Tests
{
    /// <summary>
    /// TextTable features added in 3.2: opt-in word wrap, generated columns,
    /// RenderAsTextTable extensions, property-name mapping and null/empty handling.
    /// </summary>
    public class TextTableFeatureTests
    {
        public class Ship
        {
            public string Name { get; set; }
            public int Loa { get; set; }
            public string Note { get; set; }
        }

        private static readonly string NL = Environment.NewLine;

        // ---- word wrap -----------------------------------------------------------------------

        [Fact]
        public void TableWordWrap_WrapsLongCells_AndPadsOtherColumns()
        {
            var table = new TextTable { UseWordwrap = true }.AddColumn("Ship", 6).AddColumn("LOA", 4);

            var lines = table.RenderRows(new List<string[]> { new[] { "Millennium", "35" } }, false).ToList();

            Assert.Equal(new[] { "Millen 35   ", "nium        " }, lines);
        }

        [Fact]
        public void ColumnWordWrap_OnlyWrapsThatColumn()
        {
            var table = new TextTable()
                .AddColumn(new TextColumn { Header = "A", Width = 3, UseWordwrap = true })
                .AddColumn(new TextColumn { Header = "B", Width = 3 });

            var lines = table.RenderRows(new List<string[]> { new[] { "abcdef", "uvwxyz" } }, false).ToList();

            Assert.Equal(new[] { "abc uvw ", "def     " }, lines);
        }

        [Fact]
        public void WordWrap_AppliesToObjectRows()
        {
            var table = new TextTable { UseWordwrap = true }.AddColumn("Name", 4, AlignmentType.Left, "Name");

            var lines = table.RenderRows(new[] { new Ship { Name = "Executor" } }, false).ToList();

            Assert.Equal(new[] { "Exec ", "utor " }, lines);
        }

        [Theory]
        [InlineData(AlignmentType.Left, "ab   ")]
        [InlineData(AlignmentType.Right, "   ab")]
        [InlineData(AlignmentType.Center, " ab  ")]
        public void WrappedCells_HonorAlignment(AlignmentType alignment, string expected)
        {
            var table = new TextTable { UseWordwrap = true }.AddColumn("H", 5, alignment);

            var lines = table.RenderRows(new List<string[]> { new[] { "ab" } }, false).ToList();

            Assert.Equal(expected + " ", lines.Single());
        }

        [Fact]
        public void Header_AndRows_LineUp()
        {
            var table = new TextTable().AddColumn("Name", 6).AddColumn("Age", 3, AlignmentType.Right);

            var lines = table.Render(new List<string[]> { new[] { "Ann", "3" } })
                .Split(new[] { NL }, StringSplitOptions.RemoveEmptyEntries);

            Assert.All(lines, l => Assert.Equal(lines[0].Length, l.Length));
        }

        // ---- empty / null values -------------------------------------------------------------

        [Fact]
        public void AllEmptyRow_StillRendersOneBlankLine()
        {
            var table = new TextTable().AddColumn("A", 2).AddColumn("B", 2);

            var lines = table.RenderRows(new List<string[]> { new[] { "x", "y" }, new[] { "", "" }, new[] { "z", "w" } }, false).ToList();

            Assert.Equal(new[] { "x  y  ", "      ", "z  w  " }, lines);
        }

        [Fact]
        public void NullCells_RenderAsBlank()
        {
            var table = new TextTable().AddColumn("A", 2).AddColumn("B", 2);

            var lines = table.RenderRows(new List<string[]> { new[] { null, "y" } }, false).ToList();

            Assert.Equal(new[] { "   y  " }, lines);
        }

        [Fact]
        public void NullObjectProperties_RenderAsBlank()
        {
            var lines = new TextTable().AddColumn("Note", 4, AlignmentType.Left, "Note")
                .RenderRows(new[] { new Ship { Name = "x" } }, false).ToList();

            Assert.Equal(new[] { "     " }, lines);
        }

        [Fact]
        public void RowsWiderThanColumns_AddColumns()
        {
            var table = new TextTable().AddColumn("A", 1);

            var lines = table.RenderRows(new List<string[]> { new[] { "a", "bb" } }, false).ToList();

            Assert.Equal(new[] { "a bb " }, lines);
        }

        // ---- object mapping ------------------------------------------------------------------

        [Fact]
        public void ExplicitColumns_MapByPropertyName_WhenItMatches()
        {
            var table = new TextTable().AddColumn("Loa", 4).AddColumn("Name", 6);

            var lines = table.RenderRows(new[] { new Ship { Name = "TIE", Loa = 9 } }, false).ToList();

            Assert.Equal(new[] { "9    TIE    " }, lines);
        }

        [Fact]
        public void PropertyName_OverridesTheHeader()
        {
            var table = new TextTable().AddColumn("Length", 6, AlignmentType.Right, "Loa");

            var lines = table.RenderRows(new[] { new Ship { Loa = 42 } }, false).ToList();

            Assert.Equal(new[] { "    42 " }, lines);
        }

        [Fact]
        public void ColumnWithoutPropertyName_FallsBackToHeaderThenPosition()
        {
            var table = new TextTable().AddColumn("Name", (string)null);

            var lines = table.RenderRows(new[] { new Ship { Name = "Ann" } }, false).ToList();

            Assert.Equal(new[] { "Ann  " }, lines);
        }

        [Fact]
        public void AutoColumns_IncludeHeaders()
        {
            var text = new TextTable().Render(new[] { new Ship { Name = "X", Loa = 1, Note = "n" } });

            Assert.StartsWith("Name Loa Note ", text);
        }

        [Fact]
        public void AutoColumns_SkipLeadingNullRows()
        {
            var lines = new TextTable().RenderRows(new[] { null, new Ship { Name = "X" } }, false).ToList();

            Assert.Equal(2, lines.Count);
            Assert.StartsWith("X", lines[1]);
        }

        // ---- RenderAsTextTable / generated columns -------------------------------------------

        [Fact]
        public void RenderAsTextTable_Objects()
        {
            var text = new[] { new Ship { Name = "X-Wing", Loa = 12 } }.RenderAsTextTable();

            Assert.Contains("Name", text);
            Assert.Contains("X-Wing", text);
        }

        [Fact]
        public void RenderAsTextTable_Strings_UsesGivenHeaders_WithoutTruncatingThem()
        {
            var text = new List<string[]> { new[] { "a", "b" } }.RenderAsTextTable(10, "Alpha", "Beta");

            Assert.StartsWith("Alpha Beta ", text);
        }

        [Fact]
        public void RenderAsTextTable_Strings_GeneratesOneColumnPerField()
        {
            var text = new List<string[]> { new[] { "a", "b", "c" } }.RenderAsTextTable();

            Assert.StartsWith("Col 0 Col 1 Col 2 ", text);
        }

        [Fact]
        public void RenderAsTextTable_Strings_WrapsAtMaxColumnWidth()
        {
            var text = new List<string[]> { new[] { "abcdefghijkl" } }.RenderAsTextTable(5, "H");

            var body = text.Split(new[] { NL }, StringSplitOptions.RemoveEmptyEntries).Skip(2).ToList();
            Assert.Equal(new[] { "abcde ", "fghij ", "kl    " }, body);
        }

        [Fact]
        public void RenderAsTextTable_Strings_HandlesRaggedRowsAndNulls()
        {
            var text = new List<string[]> { new[] { "a" }, new[] { "b", null, "c" } }.RenderAsTextTable();

            Assert.StartsWith("Col 0 Col 1 Col 2 ", text);
        }

        [Fact]
        public void Render_WithHeaders_GeneratesColumns()
        {
            var text = new TextTable().Render(new List<string[]> { new[] { "1", "2" } }, true, 15, "One", "Two");

            Assert.StartsWith("One Two ", text);
        }

        [Fact]
        public void Render_LegacyOverload_GeneratesColumnsWhenNoneDefined()
        {
            // 3.x rendered blank lines here; columns now come from the data (min width = "Col n")
            var text = new TextTable().Render(new List<string[]> { new[] { "abc", "de" } }, false);

            Assert.Equal("abc   de    " + NL, text);
        }
    }
}
