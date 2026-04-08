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
        // EMA (LAST VALUE - FASTEST)
        // =========================
        public static decimal EMA_Last(List<Candle> candles, int period)
        {
            if (candles == null || candles.Count < period)
                return 0;

            decimal multiplier = 2m / (period + 1);

            decimal ema = candles.Take(period).Average(x => x.Close);

            for (int i = period; i < candles.Count; i++)
            {
                ema = ((candles[i].Close - ema) * multiplier) + ema;
            }

            return ema;
        }

        // =========================
        // SMA (LAST)
        // =========================
        public static decimal SMA_Last(List<Candle> candles, int period)
        {
            if (candles == null || candles.Count < period)
                return 0;

            return candles.Skip(candles.Count - period).Average(x => x.Close);
        }

        // =========================
        // ATR (Volatility Filter)
        // =========================
        public static decimal ATR(List<Candle> candles, int period = 14)
        {
            if (candles == null || candles.Count < period + 1)
                return 0;

            var trs = new List<decimal>();

            for (int i = 1; i < candles.Count; i++)
            {
                var high = candles[i].High;
                var low = candles[i].Low;
                var prevClose = candles[i - 1].Close;

                var tr = Math.Max(high - low,
                         Math.Max(Math.Abs(high - prevClose), Math.Abs(low - prevClose)));

                trs.Add(tr);
            }

            return trs.Skip(trs.Count - period).Average();
        }

        // =========================
        // RSI (14 default)
        // =========================
        public static decimal RSI(List<Candle> candles, int period = 14)
        {
            if (candles == null || candles.Count < period + 1)
                return 50;

            decimal gain = 0;
            decimal loss = 0;

            for (int i = candles.Count - period; i < candles.Count; i++)
            {
                var change = candles[i].Close - candles[i - 1].Close;

                if (change > 0)
                    gain += change;
                else
                    loss -= change;
            }

            if (loss == 0) return 100;
            if (gain == 0) return 0;

            var rs = gain / loss;
            return 100 - (100 / (1 + rs));
        }

        // =========================
        // TREND (EMA 50/200)
        // =========================
        public static string GetTrend(List<Candle> candles)
        {
            var ema50 = EMA_Last(candles, 50);
            var ema200 = EMA_Last(candles, 200);

            return ema50 > ema200 ? "BUY" : "SELL";
        }

        // =========================
        // VOLATILITY CHECK (ATR)
        // =========================
        public static bool IsHighVolatility(List<Candle> candles, decimal minAtr)
        {
            var atr = ATR(candles);
            return atr >= minAtr;
        }

        // =========================
        // MOMENTUM FILTER (RSI)
        // =========================
        public static bool IsBullMomentum(List<Candle> candles)
        {
            return RSI(candles) > 50;
        }

        public static bool IsBearMomentum(List<Candle> candles)
        {
            return RSI(candles) < 50;
        }

        // =========================
        // REVERSAL DETECTION (CHOCH)
        // =========================
        public static bool IsReversalBear(List<Candle> candles)
        {
            if (candles.Count < 5) return false;

            int i = candles.Count - 2;

            var prevLow = candles[i - 2].Low;

            return candles[i].Close < prevLow;
        }

        public static bool IsReversalBull(List<Candle> candles)
        {
            if (candles.Count < 5) return false;

            int i = candles.Count - 2;

            var prevHigh = candles[i - 2].High;

            return candles[i].Close > prevHigh;
        }

        // =========================
        // STRONG REVERSAL (2 CANDLES)
        // =========================
        public static bool StrongBearishReversal(List<Candle> candles)
        {
            if (candles.Count < 5) return false;

            int i = candles.Count - 2;

            var c1 = candles[i - 1];
            var c2 = candles[i];

            return c1.Close > c1.Open &&   // nến xanh
                   c2.Close < c2.Open &&   // nến đỏ
                   c2.Close < c1.Low;
        }

        public static bool StrongBullishReversal(List<Candle> candles)
        {
            if (candles.Count < 5) return false;

            int i = candles.Count - 2;

            var c1 = candles[i - 1];
            var c2 = candles[i];

            return c1.Close < c1.Open &&   // nến đỏ
                   c2.Close > c2.Open &&   // nến xanh
                   c2.Close > c1.High;
        }
    }
}
