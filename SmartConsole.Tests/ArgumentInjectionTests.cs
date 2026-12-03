using System;
using System.Collections.Generic;
using Xunit;

namespace Bessett.SmartConsole.Tests
{
    /// <summary>
    /// Covers how parsed arguments are bound onto ConsoleTask properties.
    /// </summary>
    public class ArgumentInjectionTests
    {
        public class SampleTask : ConsoleTask
        {
            [DefaultArgument]
            public string Target { get; set; }

            public string Name { get; set; }
            public int Count { get; set; }
            public bool Verbose { get; set; }
            public bool? Maybe { get; set; }

            [DefaultValue("blue")]
            public string Color { get; set; }
        }

        [Fact]
        public void Arguments_BindNamedValuesToProperties()
        {
            var task = new SampleTask { Arguments = new[] { "sample", "-name", "Mark", "-count", "3" } };

            Assert.Equal("Mark", task.Name);
            Assert.Equal(3, task.Count);
        }

        [Fact]
        public void Arguments_BindingIsCaseInsensitive()
        {
            var task = new SampleTask { Arguments = new[] { "sample", "-NAME", "Mark" } };

            Assert.Equal("Mark", task.Name);
        }

        [Fact]
        public void BareBooleanFlag_IsTrue()
        {
            var task = new SampleTask { Arguments = new[] { "sample", "-verbose" } };

            Assert.True(task.Verbose);
        }

        [Fact]
        public void BareNullableBooleanFlag_IsTrue()
        {
            var task = new SampleTask { Arguments = new[] { "sample", "-maybe" } };

            Assert.True(task.Maybe);
        }

        [Theory]
        [InlineData("true", true)]
        [InlineData("false", false)]
        [InlineData("False", false)]
        public void BooleanWithValue_IsConverted(string value, bool expected)
        {
            var task = new SampleTask { Arguments = new[] { "sample", "-verbose", value } };

            Assert.Equal(expected, task.Verbose);
        }

        [Fact]
        public void BuiltInSilentFlag_IsBound()
        {
            var task = new SampleTask { Arguments = new[] { "sample", "-silent" } };

            Assert.True(task.Silent);
        }

        [Fact]
        public void FirstPositionalArgument_GoesToDefaultArgument()
        {
            var task = new SampleTask { Arguments = new[] { "sample", "server01" } };

            Assert.Equal("server01", task.Target);
        }

        [Fact]
        public void NamedDefaultArgument_WinsOverPositional()
        {
            var task = new SampleTask { Arguments = new[] { "sample", "-target", "named" } };

            Assert.Equal("named", task.Target);
        }

        [Fact]
        public void DefaultValue_AppliedAtConstruction()
        {
            var task = new SampleTask();

            Assert.Equal("blue", task.Color);
        }

        [Fact]
        public void DefaultValue_OverriddenByCommandLine()
        {
            var task = new SampleTask { Arguments = new[] { "sample", "-color", "red" } };

            Assert.Equal("red", task.Color);
        }

        [Fact]
        public void CommandArguments_ExposesParsedDictionary()
        {
            var task = new SampleTask { Arguments = new[] { "sample", "-name", "Mark" } };

            Assert.Equal("Mark", task.CommandArguments["name"]);
        }

        [Fact]
        public void UnknownArgument_Throws()
        {
            var ex = Assert.Throws<ApplicationException>(
                () => new SampleTask { Arguments = new[] { "sample", "-bogus", "x" } });

            Assert.Contains("bogus", ex.Message);
        }

        [Fact]
        public void UnconvertibleValue_ThrowsWithPropertyName()
        {
            var ex = Assert.Throws<Exception>(
                () => new SampleTask { Arguments = new[] { "sample", "-count", "lots" } });

            Assert.StartsWith("Count:", ex.Message);
        }

        [Fact]
        public void InjectObject_IgnoresFirstPositionalKey()
        {
            var task = new SampleTask();
            var args = new Dictionary<string, string>(StringComparer.InvariantCultureIgnoreCase) { ["arg1"] = "x" };

            Helpers.InjectObject(task, args);

            Assert.Null(task.Name);
        }
    }
}
