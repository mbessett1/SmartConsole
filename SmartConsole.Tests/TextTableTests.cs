using System;
using System.Collections.Generic;
using System.Linq;
using Bessett.SmartConsole.Text;
using Xunit;

namespace Bessett.SmartConsole.Tests
{
    /// <summary>
    /// Characterisation tests for TextTable as it behaves on master.
    /// Every rendered cell is padded/truncated to the column width and followed by one space.
    /// </summary>
    public class TextTableTests
    {
        static readonly string NL = Environment.NewLine;

        class Ship
        {
            public string Name { get; set; }
            public int Length { get; set; }
        }

        static readonly List<Ship> Ships = new List<Ship>
        {
            new Ship { Name = "X-Wing", Length = 105 },
            new Ship { Name = "TIE Fighter", Length = 162 },
        };

        // ---- column definitions ----------------------------------------------------------

        [Fact]
        public void AddColumn_WithoutWidth_UsesHeaderLength()
        {
            var table = new TextTable().AddColumn("Name", AlignmentType.Left);

            Assert.Equal("Name ", table.RowText("Name"));
            Assert.Equal("Bo   ", table.RowText("Bo"));
        }

        [Fact]
        public void AddColumn_IsFluent()
        {
            var table = new TextTable();

            Assert.Same(table, table.AddColumn("A", 1));
            Assert.Same(table, table.AddColumn(new TextColumn { Header = "B", Width = 1 }));
        }

        // ---- cell formatting -------------------------------------------------------------

        [Theory]
        [InlineData(AlignmentType.Left, "ab", "ab    ")]
        [InlineData(AlignmentType.Right, "ab", "   ab ")]
        [InlineData(AlignmentType.Center, "ab", " ab   ")]
        [InlineData(AlignmentType.Center, "abc", " abc  ")]
        [InlineData(AlignmentType.Left, "", "      ")]
        public void RowText_AlignsWithinWidth(AlignmentType alignment, string value, string expected)
        {
            var table = new TextTable().AddColumn("H", 5, alignment);

            Assert.Equal(expected, table.RowText(value));
        }

        [Theory]
        [InlineData(AlignmentType.Left)]
        [InlineData(AlignmentType.Right)]
        [InlineData(AlignmentType.Center)]
        public void RowText_TruncatesOverlongValues(AlignmentType alignment)
        {
            var table = new TextTable().AddColumn("H", 3, alignment);

            Assert.Equal("abc ", table.RowText("abcdef"));
        }

        [Fact]
        public void RowText_MultipleColumns_AreConcatenated()
        {
            var table = new TextTable()
                .AddColumn("Name", 6)
                .AddColumn("Qty", 4, AlignmentType.Right)
                .AddColumn("Tag", 5, AlignmentType.Center);

            Assert.Equal("Bob      12   x   ", table.RowText("Bob", "12", "x"));
        }

        [Fact]
        public void RowText_FewerValuesThanColumns_RendersOnlyProvided()
        {
            var table = new TextTable().AddColumn("A", 2).AddColumn("B", 2);

            Assert.Equal("x  ", table.RowText("x"));
        }

        [Fact]
        public void RowText_ExtraValues_AreIgnored()
        {
            var table = new TextTable().AddColumn("A", 2);

            Assert.Equal("x  ", table.RowText("x", "y", "z"));
        }

        // ---- headers ---------------------------------------------------------------------

        [Fact]
        public void HeaderText_IncludesDashMarkersByDefault()
        {
            var table = new TextTable().AddColumn("Name", 6).AddColumn("Qty", 3, AlignmentType.Right);

            Assert.Equal("Name   Qty " + NL + "------ --- " + NL, table.HeaderText());
        }

        [Fact]
        public void HeaderText_WithoutMarkers()
        {
            var table = new TextTable().AddColumn("Name", 6);

            Assert.Equal("Name   " + NL, table.HeaderText(false));
        }

        // ---- string[] rendering ----------------------------------------------------------

        [Fact]
        public void Render_StringRows_WithHeaders()
        {
            var table = new TextTable().AddColumn("Name", 6).AddColumn("Qty", 3, AlignmentType.Right);
            var rows = new List<string[]> { new[] { "Bob", "1" }, new[] { "Alice", "22" } };

            var expected =
                "Name   Qty " + NL +
                "------ --- " + NL +
                NL + // HeaderText already ends in a newline and Render appends another
                "Bob      1 " + NL +
                "Alice   22 " + NL;

            Assert.Equal(expected, table.Render(rows));
        }

        [Fact]
        public void Render_StringRows_WithoutHeaders()
        {
            var table = new TextTable().AddColumn("Name", 6);
            var rows = new List<string[]> { new[] { "Bob" } };

            Assert.Equal("Bob    " + NL, table.Render(rows, includeHeaders: false));
        }

        [Fact]
        public void RenderRows_StringRows_YieldsHeaderBlockThenOneLinePerRow()
        {
            var table = new TextTable().AddColumn("N", 3);
            var rows = new List<string[]> { new[] { "a" }, new[] { "b" } };

            var lines = table.RenderRows(rows).ToList();

            Assert.Equal(3, lines.Count);
            Assert.Equal("N   " + NL + "--- " + NL, lines[0]);
            Assert.Equal("a   ", lines[1]);
            Assert.Equal("b   ", lines[2]);
        }

        [Fact]
        public void Render_EmptyStringRows_RendersHeaderOnly()
        {
            var table = new TextTable().AddColumn("N", 3);

            Assert.Equal("N   " + NL + "--- " + NL + NL, table.Render(new List<string[]>()));
        }

        // ---- object rendering ------------------------------------------------------------

        [Fact]
        public void Render_Objects_AutoGeneratesColumnsFromProperties()
        {
            // Width = max(longest value + 1, property name length)
            //   Name:   "TIE Fighter" (11) + 1 = 12
            //   Length: "162" (3) + 1 = 4, but "Length" is 6 -> 6
            var lines = new TextTable().RenderRows(Ships).ToList();

            Assert.Equal(3, lines.Count);
            Assert.Equal("Name         Length " + NL + "------------ ------ " + NL, lines[0]);
            Assert.Equal("X-Wing       105    ", lines[1]);
            Assert.Equal("TIE Fighter  162    ", lines[2]);
        }

        [Fact]
        public void Render_AnonymousObjects_UsesPropertyNamesAsHeaders()
        {
            var lines = new TextTable()
                .RenderRows(Ships.Select(s => new { Vehicle = s.Name }), includeHeaders: true)
                .ToList();

            Assert.StartsWith("Vehicle", lines[0]);
            Assert.Equal("X-Wing       ", lines[1]);
        }

        [Fact]
        public void Render_Objects_WithExplicitColumns_MapsPropertiesPositionally()
        {
            var table = new TextTable().AddColumn("Ship", 4).AddColumn("LOA", 3, AlignmentType.Right);

            var lines = table.RenderRows(Ships, includeHeaders: false).ToList();

            Assert.Equal(new[] { "X-Wi 105 ", "TIE  162 " }, lines);
        }

        [Fact]
        public void Render_EmptyObjectList_RendersNothing()
        {
            Assert.Equal("", new TextTable().Render(new List<object>()));
        }

        // ---- word wrap helpers -----------------------------------------------------------

        [Fact]
        public void WordWrap_BreaksOnWhitespace()
        {
            var lines = TextTable.Extenions.WordWrap("the quick brown fox", 10);

            Assert.Equal(new[] { "the quick", "brown fox" }, lines);
        }

        [Fact]
        public void WordWrap_ShortText_IsSingleLine()
        {
            Assert.Equal(new[] { "short" }, TextTable.Extenions.WordWrap("short", 10));
        }

        [Fact]
        public void WordWrap_LongWordWithoutBreaks_IsHardSplit()
        {
            var lines = TextTable.Extenions.WordWrap("abcdefghij", 4);

            Assert.Equal(new[] { "abcd", "efgh", "ij" }, lines);
        }

        [Theory]
        [InlineData("a\nb")]
        [InlineData("a\r\nb")]
        [InlineData("a\rb")]
        public void WordWrap_SplitsParagraphsOnAnyNewline(string text)
        {
            Assert.Equal(new[] { "a", "b" }, TextTable.Extenions.WordWrap(text, 10));
        }

        [Theory]
        [InlineData(null)]
        [InlineData("")]
        public void WordWrap_EmptyText_ReturnsPlaceholder(string text)
        {
            Assert.Equal(new[] { "(No text)" }, TextTable.Extenions.WordWrap(text, 10));
        }

        [Fact]
        public void ToWrapped_JoinsWithSeparator()
        {
            Assert.Equal("the quick\n\tbrown fox", TextTable.Extenions.ToWrapped("the quick brown fox", 10));
            Assert.Equal("the quick|brown fox", TextTable.Extenions.ToWrapped("the quick brown fox", 10, "|"));
        }
    }
}
