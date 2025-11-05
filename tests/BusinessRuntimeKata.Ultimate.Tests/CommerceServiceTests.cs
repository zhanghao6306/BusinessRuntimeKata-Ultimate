using System;
using System.Collections.Generic;
using System.Linq;
using System.Threading;
using System.Threading.Tasks;
using Xunit;

namespace BusinessRuntimeKata.Ultimate.Tests
{
    public class CommerceServiceTests
    {
        private CommerceService NewSut() => new CommerceService();

        [Trait("Category","Basic")]
        [Fact(DisplayName="Price_Display")]
        public void Price_Display()
        {
            var sut = NewSut();
            var r = sut.CalculateDisplayPrice(12.345m, 0.1m);
            Assert.Equal(11.11m, r);
        }

        [Trait("Category","Audit")]
        [Fact(DisplayName="Price_Audit")]
        public void Price_Audit()
        {
            var sut = NewSut();
            var r = sut.CalculateAuditPrice(10.05m, 0.0m);
            Assert.Equal(10.05m, r);
        }

        [Trait("Category","Basic")]
        [Fact(DisplayName="Profile_Load_Invalid")]
        public async Task Profile_Load_Invalid()
        {
            var sut = NewSut();
            var client = new FakeProfileClient(shouldRecordCalls:true);
            await Assert.ThrowsAsync<ArgumentNullException>(async ()=> await sut.LoadCustomerProfileAsync(null, client, TimeSpan.FromMilliseconds(1)));
            await Assert.ThrowsAsync<ArgumentNullException>(async ()=> await sut.LoadCustomerProfileAsync("   ", client, TimeSpan.FromMilliseconds(1)));
            Assert.Equal(0, client.Calls);
        }

        [Trait("Category","Audit")]
        [Fact(DisplayName="Profile_Load_TimeoutBudget")]
        public async Task Profile_Load_TimeoutBudget()
        {
            var sut = NewSut();
            var client = new FakeProfileClient(delay: TimeSpan.FromMilliseconds(300));
            var sw = System.Diagnostics.Stopwatch.StartNew();
            await Assert.ThrowsAsync<TimeoutException>(async ()=> await sut.LoadCustomerProfileAsync("A", client, TimeSpan.FromMilliseconds(100)));
            sw.Stop();
            Assert.True(sw.ElapsedMilliseconds >= 80);
        }

        [Trait("Category","Basic")]
        [Fact(DisplayName="Report_Cache_SharedRefresh")]
        public async Task Report_Cache_SharedRefresh()
        {
            var sut = NewSut();
            int calls = 0;
            async Task<string> Refresh() { Interlocked.Increment(ref calls); await Task.Delay(50); return "OK"; }
            var tasks = Enumerable.Range(0, 8).Select(_ => sut.GetOrRefreshReportAsync("k", Refresh)).ToArray();
            var results = await Task.WhenAll(tasks);
            Assert.Equal(1, calls);
            Assert.All(results, r => Assert.Equal("OK", r));
        }

        [Trait("Category","Audit")]
        [Fact(DisplayName="Report_Cache_RetryAfterFailure")]
        public async Task Report_Cache_RetryAfterFailure()
        {
            var sut = NewSut();
            int calls = 0;
            async Task<string> Refresh()
            {
                int c = Interlocked.Increment(ref calls);
                if (c == 1) throw new InvalidOperationException();
                await Task.Delay(10);
                return "OK2";
            }
            var first = await Assert.ThrowsAnyAsync<Exception>(async ()=> await sut.GetOrRefreshReportAsync("x", Refresh));
            Assert.Equal(1, calls);
            var ok = await sut.GetOrRefreshReportAsync("x", Refresh);
            Assert.Equal("OK2", ok);
            Assert.True(calls >= 2);
        }

        [Trait("Category","Basic")]
        [Fact(DisplayName="Revenue_Average_Basic")]
        public void Revenue_Average_Basic()
        {
            var sut = NewSut();
            var avg = sut.AverageDailyRevenue(new[] {10,20,30});
            Assert.Equal(20.0, avg, precision: 6);
        }

        [Trait("Category","Audit")]
        [Fact(DisplayName="Revenue_Average_Empty")]
        public void Revenue_Average_Empty()
        {
            var sut = NewSut();
            Assert.True(double.IsNaN(sut.AverageDailyRevenue(Array.Empty<int>())));
        }

        private sealed class FakeProfileClient : IProfileClient
        {
            public int Calls;
            private readonly TimeSpan _delay;
            private readonly bool _record;
            public FakeProfileClient(TimeSpan? delay = null, bool shouldRecordCalls=false)
            {
                _delay = delay ?? TimeSpan.FromMilliseconds(1);
                _record = shouldRecordCalls;
            }
            public async Task<CustomerProfile> FetchAsync(string? id, CancellationToken ct)
            {
                if (_record) Interlocked.Increment(ref Calls);
                await Task.Delay(_delay, ct);
                return new CustomerProfile(id ?? "null","N/A");
            }
        }
    }
}
