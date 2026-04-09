using System;
using System.Collections.Generic;
using System.Linq;
using System.Reflection.Metadata;
using System.Text;
using System.Threading.Tasks;
using BotTr.Model;

namespace BotTr.Service
{
    public static class StrategyService
    {
        // ===== CONFIG =====
        private const int SETUP_TIMEOUT_MINUTES = 15;
        private const decimal RR = 2.0m;

        // ===== MAIN =====
        public static TradeSignal Check(List<Candle> btc, List<Candle> eth, List<Candle> h1)
        {
            if (btc == null || eth == null || h1 == null)
                return null;

            if (btc.Count < 50 || eth.Count < 50 || h1.Count < 20)
                return null;

            var atr = Indicator.ATR(btc);

            if (atr < 40 || atr > 150)
            {
                Console.WriteLine($"❌ ATR không đẹp: {atr}");
                return null;
            }

            int i = btc.Count - 2;
            var last = btc[i];

            // ===== 1. TREND H1 =====
            var trend = SMCService.GetTradeSignal(h1);
            Console.WriteLine($"[H1 GetTradeSignal TREND] {trend}");

            var info = SMCService.GetFullSMCInfoWithPrice(h1);
            Console.WriteLine($"Trend GetFullSMCInfoWithPrice: {info.trend} | Signal: {info.signal}");
            Console.WriteLine($"Range: {info.rangeLow} - {info.rangeHigh} ({info.rangePercent:F2}%)");
            Console.WriteLine($"Current Price: {info.currentPrice}");

            if (trend == "SIDEWAY")
                return null;

            // ===== 2. LIQUIDITY =====
            bool sweepLow = SMCService.SweepLow(btc);
            bool sweepHigh = SMCService.SweepHigh(btc);

            // ===== 3. SMT =====
            bool smtBull = SMCService.BullishSMT(btc, eth);
            bool smtBear = SMCService.BearishSMT(btc, eth);

            Console.WriteLine($"[SMT] Bull:{smtBull} Bear:{smtBear}");
            Console.WriteLine($"[SWEEP] Low:{sweepLow} High:{sweepHigh}");

            // ===== 4. MOMENTUM FILTER (THAY CHOCH) =====
            bool bullMomentum = Indicator.IsStrongBull(btc)
                    || Indicator.IsBullMomentum(btc);
            bool bearMomentum = Indicator.IsStrongBear(btc)
                    || Indicator.IsBearMomentum(btc);

            Console.WriteLine($"[MOMENTUM] Bull:{bullMomentum} Bear:{bearMomentum}");

            // ===== BUY SETUP =====
            if (trend == "BUY" && sweepLow && smtBull && bullMomentum)
            {
                Console.WriteLine(">>> BUY SETUP");

                return new TradeSignal
                {
                    Type = "SETUP_BUY",
                    SL = last.Low,
                    Time = DateTime.UtcNow
                };
            }

            // ===== SELL SETUP =====
            if (trend == "SELL" && sweepHigh && smtBear && bearMomentum)
            {
                Console.WriteLine(">>> SELL SETUP");

                return new TradeSignal
                {
                    Type = "SETUP_SELL",
                    SL = last.High,
                    Time = DateTime.UtcNow
                };
            }

            return null;
        }

        // ===== CONFIRM + ENTRY =====
        public static TradeSignal ConfirmEntry(List<Candle> btc, TradeSignal setup)
        {
            if (btc == null || btc.Count < 50 || setup == null)
                return null;

            // ===== TIMEOUT =====
            if (DateTime.UtcNow - setup.Time > TimeSpan.FromMinutes(SETUP_TIMEOUT_MINUTES))
            {
                Console.WriteLine("❌ Setup expired");
                return null;
            }

            int i = btc.Count - 2;

            // ===== BOS =====
            bool bosBull = SMCService.BreakStructureBull(btc);
            bool bosBear = SMCService.BreakStructureBear(btc);

            Console.WriteLine($"[BOS] Bull:{bosBull} Bear:{bosBear}");

            // ===== BUY =====
            if (setup.Type == "SETUP_BUY" && bosBull)
            {
                var ob = OBService.GetBullishOB(btc);
                var fvg = FVGService.GetBullishFVG(btc);

                if (ob == null && fvg == null)
                {
                    Console.WriteLine("❌ No OB/FVG → skip BUY");
                    return null;
                }

                decimal low = ob?.low ?? fvg.Value.low;
                decimal high = ob?.high ?? fvg.Value.high;

                var entry = (low + high) / 2;

                Console.WriteLine("ENTRY BUY");

                return new TradeSignal
                {
                    Type = "WAIT_BUY",
                    EntryZoneLow = low,
                    EntryZoneHigh = high,
                    SL = setup.SL,
                    TP = CalculateTP(entry, setup.SL, RR),
                    Time = DateTime.UtcNow
                };
            }

            // ===== SELL =====
            if (setup.Type == "SETUP_SELL" && bosBear)
            {
                var ob = OBService.GetBearishOB(btc);
                var fvg = FVGService.GetBearishFVG(btc);

                if (ob == null && fvg == null)
                {
                    Console.WriteLine("❌ No OB/FVG → skip SELL");
                    return null;
                }

                decimal low = ob?.low ?? fvg.Value.low;
                decimal high = ob?.high ?? fvg.Value.high;

                var entry = (low + high) / 2;

                Console.WriteLine("ENTRY SELL");

                return new TradeSignal
                {
                    Type = "WAIT_SELL",
                    EntryZoneLow = low,
                    EntryZoneHigh = high,
                    SL = setup.SL,
                    TP = CalculateTP(entry, setup.SL, RR),
                    Time = DateTime.UtcNow
                };
            }

            return null;
        }

        // ===== TP CALC =====
        private static decimal CalculateTP(decimal entry, decimal sl, decimal rr)
        {
            var risk = Math.Abs(entry - sl);

            if (entry > sl) // BUY
                return entry + risk * rr;
            else // SELL
                return entry - risk * rr;
        }


    }
}
