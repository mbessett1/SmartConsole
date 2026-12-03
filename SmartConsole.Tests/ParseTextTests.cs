using Xunit;

namespace Bessett.SmartConsole.Tests
{
    /// <summary>
    /// Covers Helpers.ParseText (delimited line splitting used by the shell).
    /// </summary>
    public class ParseTextTests
    {
        [Fact]
        public void SplitsOnDelimiter()
        {
            var result = Helpers.ParseText("a,b,c", out var incomplete);

            Assert.False(incomplete);
            Assert.Equal(new[] { "a", "b", "c" }, result);
        }

        [Fact]
        public void EmptyFieldsArePreserved()
        {
            var result = Helpers.ParseText("a,,c,", out _);

            Assert.Equal(new[] { "a", "", "c", "" }, result);
        }

        [Fact]
        public void QuotedDelimiter_IsKeptInField()
        {
            var result = Helpers.ParseText("\"a,b\",c", out _);

            Assert.Equal(new[] { "a,b", "c" }, result);
        }

        [Fact]
        public void DoubledQuote_IsUnescaped()
        {
            var result = Helpers.ParseText("\"say \"\"hi\"\"\",x", out _);

            Assert.Equal(new[] { "say \"hi\"", "x" }, result);
        }

        [Fact]
        public void UnterminatedQuote_ReturnsNullAndFlagsIncomplete()
        {
            var result = Helpers.ParseText("\"open,field", out var incomplete);

            Assert.True(incomplete);
            Assert.Null(result);
        }

        [Fact]
        public void CustomDelimiters_AreHonoured()
        {
            var result = Helpers.ParseText("run 'two words' now", out _, ' ', '\'');

            Assert.Equal(new[] { "run", "two words", "now" }, result);
        }

        [Theory]
        [InlineData("yes", true)]
        [InlineData("YES", true)]
        [InlineData("true", true)]
        [InlineData("True", true)]
        [InlineData("no", false)]
        [InlineData("1", false)]
        [InlineData("", false)]
        public void AsBool_AcceptsYesAndTrue(string input, bool expected)
        {
            Assert.Equal(expected, input.AsBool());
        }
    }
}
