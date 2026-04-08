using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using System.Threading.Tasks;
using BotTr.Model;

namespace BotTr.Service
{
    public static class SMCService
    {
        // ===== SWING =====
        public static bool IsSwingHigh(List<Candle> c, int i)
        {
            if (i < 2 || i > c.Count - 3) return false;

            return c[i].High > c[i - 1].High &&
                   c[i].High > c[i - 2].High &&
                   c[i].High > c[i + 1].High &&
                   c[i].High > c[i + 2].High;
        }

        public static bool IsSwingLow(List<Candle> c, int i)
        {
            if (i < 2 || i > c.Count - 3) return false;

            return c[i].Low < c[i - 1].Low &&
                   c[i].Low < c[i - 2].Low &&
                   c[i].Low < c[i + 1].Low &&
                   c[i].Low < c[i + 2].Low;
        }

        // ===== GET SWINGS =====
        public static List<int> GetSwingHighs(List<Candle> c)
        {
            var result = new List<int>();

            for (int i = 2; i < c.Count - 2; i++)
                if (IsSwingHigh(c, i))
                    result.Add(i);

            return result;
        }

        public static List<int> GetSwingLows(List<Candle> c)
        {
            var result = new List<int>();

            for (int i = 2; i < c.Count - 2; i++)
                if (IsSwingLow(c, i))
                    result.Add(i);

            return result;
        }

        // ===== LIQUIDITY (Equal High / Low) =====
        public static bool HasEqualHigh(List<Candle> c, int i, decimal tolerance = 0.001m)
        {
            for (int j = i - 10; j < i; j++)
            {
                if (j < 0) continue;

                var diff = Math.Abs(c[j].High - c[i].High) / c[i].High;
                if (diff < tolerance)
                    return true;
            }

            return false;
        }

        public static bool HasEqualLow(List<Candle> c, int i, decimal tolerance = 0.001m)
        {
            for (int j = i - 10; j < i; j++)
            {
                if (j < 0) continue;

                var diff = Math.Abs(c[j].Low - c[i].Low) / c[i].Low;
                if (diff < tolerance)
                    return true;
            }

            return false;
        }

        // ===== SWEEP (chuẩn ICT) =====
        public static bool SweepLow(List<Candle> c)
        {
            int i = c.Count - 2;

            var swingLows = GetSwingLows(c);

            foreach (var idx in swingLows)
            {
                if (idx >= i) continue;

                var level = c[idx].Low;

                // sweep: phá xuống rồi đóng lên
                if (c[i].Low < level && c[i].Close > level)
                    return true;
            }

            return false;
        }

        public static bool SweepHigh(List<Candle> c)
        {
            int i = c.Count - 2;

            var swingHighs = GetSwingHighs(c);

            foreach (var idx in swingHighs)
            {
                if (idx >= i) continue;

                var level = c[idx].High;

                if (c[i].High > level && c[i].Close < level)
                    return true;
            }

            return false;
        }

        // ===== BOS =====
        public static bool BreakStructureBull(List<Candle> c)
        {
            int i = c.Count - 2;

            var swingHighs = GetSwingHighs(c);
            var lastSwing = swingHighs.LastOrDefault(x => x < i);

            if (lastSwing == 0) return false;

            return c[i].Close > c[lastSwing].High;
        }

        public static bool BreakStructureBear(List<Candle> c)
        {
            int i = c.Count - 2;

            var swingLows = GetSwingLows(c);
            var lastSwing = swingLows.LastOrDefault(x => x < i);

            if (lastSwing == 0) return false;

            return c[i].Close < c[lastSwing].Low;
        }

        // ===== SMT =====
        public static bool BullishSMT(List<Candle> btc, List<Candle> eth)
        {
            int i = btc.Count - 2;

            var btcLows = GetSwingLows(btc);
            var ethLows = GetSwingLows(eth);

            var btcLast = btcLows.LastOrDefault(x => x < i);
            var ethLast = ethLows.LastOrDefault(x => x < i);

            if (btcLast == 0 || ethLast == 0) return false;

            return btc[i].Low < btc[btcLast].Low &&
                   eth[i].Low >= eth[ethLast].Low;
        }

        public static bool BearishSMT(List<Candle> btc, List<Candle> eth)
        {
            int i = btc.Count - 2;

            var btcHighs = GetSwingHighs(btc);
            var ethHighs = GetSwingHighs(eth);

            var btcLast = btcHighs.LastOrDefault(x => x < i);
            var ethLast = ethHighs.LastOrDefault(x => x < i);

            if (btcLast == 0 || ethLast == 0) return false;

            return btc[i].High > btc[btcLast].High &&
                   eth[i].High <= eth[ethLast].High;
        }

        // ===== SESSION =====
        public static bool IsTradingSession()
        {
            var hour = DateTime.UtcNow.Hour;
            return (hour >= 7 && hour <= 10) || (hour >= 13 && hour <= 16);
        }

        public static string GetStructureTrend(List<Candle> candles)
        {
            int i = candles.Count - 2;

            var high1 = candles[i].High;
            var high2 = candles[i - 2].High;

            var low1 = candles[i].Low;
            var low2 = candles[i - 2].Low;

            if (high1 > high2 && low1 > low2)
                return "BUY";

            return "SELL";
        }

        public static bool ChochBull(List<Candle> candles)
        {
            int i = candles.Count - 2;

            return candles[i].Close > candles[i - 2].High;
        }

        public static bool ChochBear(List<Candle> candles)
        {
            int i = candles.Count - 2;

            return candles[i].Close < candles[i - 2].Low;
        }
    }
}
