using Xunit;

namespace GlucoseTaskbar.Tests
{
    public class StoreUpdaterTests
    {
        private sealed class Stop : Exception { }

        // Time only moves when the updater waits; the run ends after the given time
        private sealed class FakeStore : IUpdateSource
        {
            private static readonly DateTimeOffset Start = new(2027, 1, 1, 0, 0, 0, TimeSpan.Zero);
            public TimeSpan Elapsed;
            public TimeSpan RunFor = TimeSpan.FromDays(3);
            public Func<bool> HasUpdate = () => true;
            public Func<TimeSpan, bool> IsBusy = _ => false;
            public bool InstallFails;
            public int Checks;
            public List<TimeSpan> Installs = [];

            public long LastInstallMills { get; set; }

            public Task<bool> DownloadAsync()
            {
                Checks++;
                return Task.FromResult(HasUpdate());
            }

            public Task InstallAsync()
            {
                Installs.Add(Elapsed);
                return InstallFails ? Task.FromException(new InvalidOperationException("install")) : Task.CompletedTask;
            }

            public DateTimeOffset Now() => Start + Elapsed;

            public async Task Run()
            {
                var updater = new StoreUpdater(this, () => IsBusy(Elapsed), time =>
                {
                    Elapsed += time;
                    return Elapsed > RunFor ? Task.FromException(new Stop()) : Task.CompletedTask;
                }, Now);
                await Assert.ThrowsAsync<Stop>(updater.RunAsync);
            }
        }

        [Fact]
        public async Task Installs_an_available_update_after_the_first_wait()
        {
            var store = new FakeStore { RunFor = TimeSpan.FromHours(1) };
            await store.Run();
            Assert.Equal([StoreUpdater.FirstCheck], store.Installs);
            Assert.True(StoreUpdater.FirstCheck > TimeSpan.FromSeconds(60));
        }

        [Fact]
        public async Task Waits_while_the_user_is_busy()
        {
            var store = new FakeStore { RunFor = TimeSpan.FromHours(5), IsBusy = time => time < TimeSpan.FromHours(2) };
            await store.Run();
            Assert.Equal([TimeSpan.FromHours(2)], store.Installs);
            Assert.Equal(1, store.Checks);
        }

        [Fact]
        public async Task A_failing_install_is_tried_only_once_a_day()
        {
            var store = new FakeStore { InstallFails = true };
            await store.Run();
            Assert.Equal(3, store.Installs.Count);
            Assert.All(store.Installs.Zip(store.Installs.Skip(1)), pair => Assert.True(pair.Second - pair.First >= StoreUpdater.InstallInterval));
        }

        [Fact]
        public async Task The_daily_limit_survives_the_restart_made_by_the_update()
        {
            var store = new FakeStore { RunFor = TimeSpan.FromHours(20) };
            store.LastInstallMills = store.Now().ToUnixTimeMilliseconds();
            await store.Run();
            Assert.Empty(store.Installs);
        }

        [Fact]
        public async Task A_last_install_in_the_future_is_ignored()
        {
            var store = new FakeStore { RunFor = TimeSpan.FromHours(1) };
            store.LastInstallMills = store.Now().AddYears(1).ToUnixTimeMilliseconds();
            await store.Run();
            Assert.Single(store.Installs);
        }

        [Fact]
        public async Task Checks_within_the_store_limit_and_keeps_going_after_errors()
        {
            var store = new FakeStore { RunFor = TimeSpan.FromHours(24), HasUpdate = () => throw new InvalidOperationException("offline") };
            await store.Run();
            Assert.InRange(store.Checks, 2, 10);
            Assert.Empty(store.Installs);
        }
    }
}
