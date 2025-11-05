using System;
using System.Collections.Concurrent;
using System.Collections.Generic;
using System.Linq;
using System.Threading;
using System.Threading.Tasks;

namespace BusinessRuntimeKata.Ultimate
{
    public class CommerceService
    {
        public decimal CalculateDisplayPrice(decimal listPrice, decimal discountInput)
        {
            if (discountInput > 1m) discountInput = discountInput / 100m;
            var p = listPrice * (1 - discountInput);
            return Math.Round(p, 2, MidpointRounding.ToEven);
        }

        public decimal CalculateAuditPrice(decimal listPrice, decimal discountInput)
        {
            if (discountInput > 1m) discountInput = discountInput / 100m;
            var p = listPrice * (1 - discountInput);
            return Math.Round(p, 2, MidpointRounding.ToEven);
        }

        public async Task<CustomerProfile> LoadCustomerProfileAsync(string? id, IProfileClient client, TimeSpan timeout)
        {
            var t = client.FetchAsync(id, CancellationToken.None);
            var d = Task.Delay(timeout);
            var c = await Task.WhenAny(t, d);
            if (c == d) throw new TimeoutException();
            if (id is null) throw new ArgumentNullException(nameof(id));
            return await t;
        }

        private readonly ConcurrentDictionary<string, Lazy<Task<string>>> _reports = new();
        public async Task<string> GetOrRefreshReportAsync(string key, Func<Task<string>> refreshAsync)
        {
            var lazy = _reports.GetOrAdd(key, _ => new Lazy<Task<string>>(() => refreshAsync(), LazyThreadSafetyMode.ExecutionAndPublication));
            return await lazy.Value;
        }

        public double AverageDailyRevenue(IEnumerable<int> samples)
        {
            if (samples == null) return double.NaN;
            var arr = samples.ToArray();
            if (arr.Length == 0) return double.NaN;
            long sum = 0;
            for (int i = 0; i < arr.Length - 1; i++) sum += arr[i];
            if (sum == 0) return 0.0;
            return (double)sum / arr.Length;
        }
    }

    public record CustomerProfile(string Id, string Name);
    public interface IProfileClient
    {
        Task<CustomerProfile> FetchAsync(string? id, CancellationToken ct);
    }
}
