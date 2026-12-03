using System;
using System.Threading;
using System.Threading.Tasks;
using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.Options;
using Xunit;

namespace Bessett.SmartConsole.Tests
{
    [Collection(ConsoleCollection.Name)]
    public class ServiceTests
    {
        public ServiceTests() => TestTasks.Register();

        private static SmartConsoleService NewService(SmartConsoleOptions options) =>
            new SmartConsoleService(new ConfigurationBuilder().Build(), Options.Create(options));

        [Fact]
        public async Task Service_RunsTheShell_UntilExit()
        {
            using (var console = new ConsoleCapture("cmod -Name svc\nexit\n"))
            {
                var service = NewService(new SmartConsoleOptions { Prompt = () => "svc> " });

                await service.StartAsync(CancellationToken.None);
                var stop = service.StopAsync(CancellationToken.None);

                Assert.Same(stop, await Task.WhenAny(stop, Task.Delay(TimeSpan.FromSeconds(10))));
                Assert.Contains("svc> ", console.Output);
                Assert.Contains("svc|0|False|blue", console.Output);
            }
        }

        [Fact]
        public async Task Service_StartAsync_ReturnsImmediately()
        {
            using (new ConsoleCapture("exit\n"))
            {
                var service = NewService(new SmartConsoleOptions());

                var start = service.StartAsync(CancellationToken.None);

                Assert.True(start.IsCompleted);
                await start;
                await service.StopAsync(CancellationToken.None);
            }
        }

        [Fact]
        public async Task Service_EndOfInput_Stops()
        {
            using (new ConsoleCapture(""))
            {
                var service = NewService(new SmartConsoleOptions());

                await service.StartAsync(CancellationToken.None);
                var stop = service.StopAsync(CancellationToken.None);

                Assert.Same(stop, await Task.WhenAny(stop, Task.Delay(TimeSpan.FromSeconds(10))));
            }
        }
    }
}
