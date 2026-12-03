using System;
using System.Collections.Generic;
using Xunit;

namespace Bessett.SmartConsole.Tests
{
    /// <summary>
    /// Covers Helpers.ParseCommandArguments. By convention args[0] is the task name and is skipped.
    /// </summary>
    public class ArgumentParserTests
    {
        static Dictionary<string, string> Parse(params string[] args) => Helpers.ParseCommandArguments(args);

        [Fact]
        public void TaskNameOnly_ReturnsEmpty()
        {
            Assert.Empty(Parse("mytask"));
        }

        [Fact]
        public void EmptyArray_ReturnsEmpty()
        {
            Assert.Empty(Parse());
        }

        [Fact]
        public void NamedArgument_MapsIdentifierToValue()
        {
            var result = Parse("mytask", "-name", "value");

            Assert.Single(result);
            Assert.Equal("value", result["name"]);
        }

        [Fact]
        public void MultipleNamedArguments_AreAllCaptured()
        {
            var result = Parse("mytask", "-host", "localhost", "-port", "8080");

            Assert.Equal(2, result.Count);
            Assert.Equal("localhost", result["host"]);
            Assert.Equal("8080", result["port"]);
        }

        [Fact]
        public void Keys_AreCaseInsensitive()
        {
            var result = Parse("mytask", "-Name", "value");

            Assert.Equal("value", result["name"]);
            Assert.Equal("value", result["NAME"]);
        }

        [Fact]
        public void TrailingFlag_HasNullValue()
        {
            var result = Parse("mytask", "-verbose");

            Assert.True(result.ContainsKey("verbose"));
            Assert.Null(result["verbose"]);
        }

        [Fact]
        public void FlagFollowedByAnotherFlag_HasNullValue()
        {
            var result = Parse("mytask", "-silent", "-name", "value");

            Assert.Null(result["silent"]);
            Assert.Equal("value", result["name"]);
        }

        [Fact]
        public void PositionalArgument_IsKeyedByItsIndex()
        {
            var result = Parse("mytask", "first");

            Assert.Equal("first", result["arg1"]);
        }

        [Fact]
        public void PositionalArguments_UseAbsoluteIndexNotOrdinal()
        {
            // "second" sits at args[4], so its key is arg4 rather than arg2.
            var result = Parse("mytask", "first", "-name", "value", "second");

            Assert.Equal("first", result["arg1"]);
            Assert.Equal("value", result["name"]);
            Assert.Equal("second", result["arg4"]);
        }

        [Fact]
        public void ValueContainingSpaces_IsPreserved()
        {
            var result = Parse("mytask", "-message", "hello world");

            Assert.Equal("hello world", result["message"]);
        }

        [Fact]
        public void DuplicateIdentifier_Throws()
        {
            Assert.Throws<ArgumentException>(() => Parse("mytask", "-name", "a", "-NAME", "b"));
        }
    }
}
