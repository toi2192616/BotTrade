using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using System.Threading.Tasks;

namespace BotTr.Model
{
    public static class Indicator
    {
        // =========================
        // ATR (Volatility - optional filter)
        // =========================
        public static decimal ATR(List<Candle> candles, int period = 14)
        {
            if (candles == null || candles.Count < period + 1)
                return 0;

            decimal sumTR = 0;

            for (int i = candles.Count - period; i < candles.Count; i++)
            {
                var high = candles[i].High;
                var low = candles[i].Low;
                var prevClose = candles[i - 1].Close;

                var tr = Math.Max(high - low,
                         Math.Max(Math.Abs(high - prevClose), Math.Abs(low - prevClose)));

                sumTR += tr;
            }

            return sumTR / period;
        }

        // =========================
        // STRONG CANDLE (KEY)
        // =========================
        public static bool IsStrongBull(List<Candle> c)
        {
            int i = c.Count - 2;

            var body = Math.Abs(c[i].Close - c[i].Open);
            var range = c[i].High - c[i].Low;

            if (range == 0) return false;

            return c[i].Close > c[i].Open &&
                   body / range > 0.6m; // ít râu → lực mạnh
        }

        public static bool IsStrongBear(List<Candle> c)
        {
            int i = c.Count - 2;

            var body = Math.Abs(c[i].Close - c[i].Open);
            var range = c[i].High - c[i].Low;

            if (range == 0) return false;

            return c[i].Close < c[i].Open &&
                   body / range > 0.6m;
        }

        // =========================
        // BREAK STRUCTURE NHỎ (Momentum thật)
        // =========================
        public static bool BreakPrevHigh(List<Candle> c)
        {
            int i = c.Count - 2;
            return c[i].Close > c[i - 1].High;
        }

        public static bool BreakPrevLow(List<Candle> c)
        {
            int i = c.Count - 2;
            return c[i].Close < c[i - 1].Low;
        }

        // =========================
        // FINAL MOMENTUM (BEST)
        // =========================
        public static bool IsBullMomentum(List<Candle> c)
        {
            return IsStrongBull(c) || BreakPrevHigh(c);
        }

        public static bool IsBearMomentum(List<Candle> c)
        {
            return IsStrongBear(c) || BreakPrevLow(c);
        }

        // =========================
        // SIDEWAY FILTER (rất quan trọng)
        // =========================
        public static bool IsSideway(List<Candle> c, decimal thresholdPercent = 0.003m)
        {
            int lookback = 10;

            if (c.Count < lookback)
                return true;

            var recent = c.Skip(c.Count - lookback).ToList();

            var high = recent.Max(x => x.High);
            var low = recent.Min(x => x.Low);

            var range = (high - low) / low;

            return range < thresholdPercent; // nhỏ → sideway
        }
    }
}
