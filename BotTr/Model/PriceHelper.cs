using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using System.Threading.Tasks;

namespace BotTr.Model
{
    public static class PriceHelper
    {
        // ===== CHECK DISCOUNT (BUY ZONE) =====
        public static bool IsDiscount(List<Candle> candles)
        {
            int lookback = 20;

            var recent = candles.Skip(Math.Max(0, candles.Count - lookback)).ToList();

            var high = recent.Max(x => x.High);
            var low = recent.Min(x => x.Low);

            var currentPrice = candles[^2].Close;

            var mid = (high + low) / 2;

            return currentPrice < mid;
        }

        // ===== CHECK PREMIUM (SELL ZONE) =====
        public static bool IsPremium(List<Candle> candles)
        {
            int lookback = 20;

            var recent = candles.Skip(Math.Max(0, candles.Count - lookback)).ToList();

            var high = recent.Max(x => x.High);
            var low = recent.Min(x => x.Low);

            var currentPrice = candles[^2].Close;

            var mid = (high + low) / 2;

            return currentPrice > mid;
        }
    }
}
