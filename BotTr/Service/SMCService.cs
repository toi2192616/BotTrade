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
        public static List<int> GetSwingHighs(List<Candle> candles, int lookback = 2)
        {
            var result = new List<int>();
            for (int i = lookback; i < candles.Count - lookback; i++)
            {
                bool isHigh = true;
                for (int j = 1; j <= lookback; j++)
                {
                    if (candles[i].High <= candles[i - j].High ||
                        candles[i].High <= candles[i + j].High)
                    {
                        isHigh = false;
                        break;
                    }
                }
                if (isHigh) result.Add(i);
            }
            return result;
        }

        public static List<int> GetSwingLows(List<Candle> candles, int lookback = 2)
        {
            var result = new List<int>();
            for (int i = lookback; i < candles.Count - lookback; i++)
            {
                bool isLow = true;
                for (int j = 1; j <= lookback; j++)
                {
                    if (candles[i].Low >= candles[i - j].Low ||
                        candles[i].Low >= candles[i + j].Low)
                    {
                        isLow = false;
                        break;
                    }
                }
                if (isLow) result.Add(i);
            }
            return result;
        }

        // ===== SWEEP =====
        public static bool SweepLow(List<Candle> c)
        {
            int i = c.Count - 2;
            var swingLows = GetSwingLows(c);
            foreach (var idx in swingLows)
            {
                if (idx >= i) continue;
                var level = c[idx].Low;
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

        // ===== RANGE =====
        public static (decimal high, decimal low) GetRange(List<Candle> c, int lookback = 30)
        {
            var recent = c.Skip(Math.Max(0, c.Count - lookback)).ToList();
            var high = recent.Max(x => x.High);
            var low = recent.Min(x => x.Low);
            return (high, low);
        }

        public static bool IsWideRange(List<Candle> c, decimal minPercent = 0.5m)
        {
            var (high, low) = GetRange(c);
            var rangePercent = (high - low) / low * 100;
            return rangePercent >= minPercent;
        }

        // ===== SIDEWAY SIGNAL =====
        public static string GetSidewaySignal(List<Candle> c)
        {
            if (!IsWideRange(c)) return "NONE";
            if (SweepLow(c)) return "BUY";
            if (SweepHigh(c)) return "SELL";
            return "NONE";
        }

        // ===== TREND =====
        public static string GetSMCTrend(List<Candle> candles)
        {
            if (candles == null || candles.Count < 50)
                return "NONE";

            var highs = GetSwingHighs(candles);
            var lows = GetSwingLows(candles);
            if (highs.Count < 3 || lows.Count < 3)
                return "NONE";

            int bullish = 0, bearish = 0;
            for (int i = 1; i <= 2; i++)
            {
                var h1 = candles[highs[^i]].High;
                var h2 = candles[highs[^(i + 1)]].High;
                var l1 = candles[lows[^i]].Low;
                var l2 = candles[lows[^(i + 1)]].Low;
                if (h1 > h2 && l1 > l2) bullish++;
                if (h1 < h2 && l1 < l2) bearish++;
            }

            if (bullish >= 2) return "BUY";
            if (bearish >= 2) return "SELL";
            return "SIDEWAY";
        }

        // ===== SIGNAL CHUNG =====
        public static string GetTradeSignal(List<Candle> candles)
        {
            if (candles == null || candles.Count < 50) return "NONE";

            var trend = GetSMCTrend(candles);

            if (trend == "BUY" && SweepLow(candles) && BreakStructureBull(candles)) return "BUY";
            if (trend == "SELL" && SweepHigh(candles) && BreakStructureBear(candles)) return "SELL";

            if (trend == "SIDEWAY")
            {
                var sideway = GetSidewaySignal(candles);
                if (sideway != "NONE") return sideway;
            }

            return "NONE";
        }

        // ===== RANGE + GIÁ HIỆN TẠI =====
        public static (decimal rangeHigh, decimal rangeLow, decimal rangePercent, decimal currentPrice) GetRangeInfoWithPrice(List<Candle> c, int lookback = 30)
        {
            var (high, low) = GetRange(c, lookback);
            var percent = low == 0 ? 0 : (high - low) / low * 100;
            var currentPrice = c[^1].Close;
            return (high, low, percent, currentPrice);
        }

        public static (string trend, string signal, decimal rangeHigh, decimal rangeLow, decimal rangePercent, decimal currentPrice) GetFullSMCInfoWithPrice(List<Candle> candles)
        {
            if (candles == null || candles.Count < 50)
                return ("NONE", "NONE", 0, 0, 0, 0);

            var trend = GetSMCTrend(candles);
            var signal = GetTradeSignal(candles);
            var (rangeHigh, rangeLow, rangePercent, currentPrice) = GetRangeInfoWithPrice(candles);

            return (trend, signal, rangeHigh, rangeLow, rangePercent, currentPrice);
        }

        // ===== M5 SCALP + H1 TREND =====
        public static string GetScalpSignalM5WithH1Trend(List<Candle> candlesM5, List<Candle> candlesH1, decimal thresholdPercent = 0.2m)
        {
            var trendH1 = GetSMCTrend(candlesH1);
            var (rangeHigh, rangeLow, rangePercent, currentPrice) = GetRangeInfoWithPrice(candlesM5, 30);

            // Check sideway scalp
            string scalpSignal = "NONE";
            if (IsWideRange(candlesM5, 0.2m))
            {
                if ((currentPrice - rangeLow) / rangeLow * 100 <= thresholdPercent && candlesM5[^1].Close > candlesM5[^1].Open)
                    scalpSignal = "BUY";
                else if ((rangeHigh - currentPrice) / rangeHigh * 100 <= thresholdPercent && candlesM5[^1].Close < candlesM5[^1].Open)
                    scalpSignal = "SELL";
            }

            // Filter theo trend H1
            if (trendH1 == "BUY" && scalpSignal == "BUY") return "BUY";
            if (trendH1 == "SELL" && scalpSignal == "SELL") return "SELL";
            if (trendH1 == "SIDEWAY") return scalpSignal;

            return "NONE";
        }

        // ===== CHẠY BOT INTRADAY M5 =====
        public static void RunIntradayScalpM5WithH1(List<Candle> candlesM5, List<Candle> candlesH1)
        {
            var trendH1 = GetSMCTrend(candlesH1);
            var signal = GetScalpSignalM5WithH1Trend(candlesM5, candlesH1, 0.2m);
            var (rangeHigh, rangeLow, rangePercent, currentPrice) = GetRangeInfoWithPrice(candlesM5, 30);

            Console.WriteLine($"Trend H1: {trendH1} | Signal M5: {signal}");
            Console.WriteLine($"Range M5: {rangeLow} - {rangeHigh} ({rangePercent:F2}%) | Current Price: {currentPrice}");
        }

        public static bool BullishSMT(List<Candle> btc, List<Candle> eth, int lookback = 20)
        {
            int i = btc.Count - 2;

            var btcLows = GetSwingLows(btc, 2);
            var ethLows = GetSwingLows(eth, 2);

            var btcLast = btcLows.LastOrDefault(x => x < i);
            var ethLast = ethLows.LastOrDefault(x => x < i);

            if (btcLast == 0 || ethLast == 0) return false;

            // BTC phá xuống low trước đó, ETH không phá → Bullish SMT
            return btc[i].Low < btc[btcLast].Low &&
                   eth[i].Low >= eth[ethLast].Low;
        }

        public static bool BearishSMT(List<Candle> btc, List<Candle> eth, int lookback = 20)
        {
            int i = btc.Count - 2;

            var btcHighs = GetSwingHighs(btc, 2);
            var ethHighs = GetSwingHighs(eth, 2);

            var btcLast = btcHighs.LastOrDefault(x => x < i);
            var ethLast = ethHighs.LastOrDefault(x => x < i);

            if (btcLast == 0 || ethLast == 0) return false;

            // BTC phá lên high trước đó, ETH không phá → Bearish SMT
            return btc[i].High > btc[btcLast].High &&
                   eth[i].High <= eth[ethLast].High;
        }
    }
}
