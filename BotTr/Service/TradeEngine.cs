using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Text;
using System.Threading.Tasks;
using BotTr.Model;
using Microsoft.ML;

namespace BotTr.Service
{
    public class TradeEngine
    {
        private readonly object _lock = new object();
        public PaperTrade CurrentTrade { get; private set; }
        public TradeSignal PendingSignal { get; private set; }
        public TradeSignal PendingSetup { get; set; }
        public DateTime PendingTime { get; set; }

        // ===== CONFIG =====
        private const decimal RR_BE = 1.0m;         // RR để dời BE
        private const decimal TRAIL_PERCENT = 0.1m; // trailing 0.1%

        // ===== OPEN TRADE =====
        public void OpenTrade(TradeSignal s)
        {
            lock (_lock)
            {
                if (CurrentTrade != null && !CurrentTrade.IsClosed)
                    return;

                CurrentTrade = new PaperTrade
                {
                    Type = s.Type,
                    Entry = s.Entry,
                    TP = s.TP,
                    SL = s.SL,
                    OpenTime = DateTime.UtcNow
                };

                LogTrade("OPEN", CurrentTrade);
            }
        }

        // ===== SET PENDING SIGNAL =====
        public void SetPending(TradeSignal signal)
        {
            lock (_lock)
            {
                if (CurrentTrade != null && !CurrentTrade.IsClosed)
                    return;

                PendingSignal = signal;
                PendingTime = DateTime.UtcNow;

                LogPending("SETUP", signal);
            }
        }

        // ===== UPDATE PRICE (REALTIME) =====
        public void UpdatePrice(decimal price, List<Candle> btc = null, List<Candle> eth = null)
        {
            lock (_lock)
            {
                // ===== 1. TIMEOUT PENDING =====
                if (PendingSignal != null && (DateTime.UtcNow - PendingTime).TotalMinutes > 10)
                {
                    LogPending("EXPIRED", PendingSignal);
                    PendingSignal = null;
                }

                // ===== 2. CHECK ENTRY =====
                if (PendingSignal != null && (CurrentTrade == null || CurrentTrade.IsClosed))
                {
                    var s = PendingSignal;

                    // BUY
                    if (s.Type == "WAIT_BUY" && price >= s.EntryZoneLow && price <= s.EntryZoneHigh)
                    {
                        s.Entry = price;
                        OpenTrade(new TradeSignal
                        {
                            Type = "BUY",
                            Entry = price,
                            SL = s.SL,
                            TP = s.TP
                        });
                        PendingSignal = null;
                        return;
                    }

                    // SELL
                    if (s.Type == "WAIT_SELL" && price <= s.EntryZoneHigh && price >= s.EntryZoneLow)
                    {
                        s.Entry = price;
                        OpenTrade(new TradeSignal
                        {
                            Type = "SELL",
                            Entry = price,
                            SL = s.SL,
                            TP = s.TP
                        });
                        PendingSignal = null;
                        return;
                    }
                }

                // ===== 3. UPDATE TRADE =====
                if (CurrentTrade == null || CurrentTrade.IsClosed) return;

                var t = CurrentTrade;

                // ===== 3.1 TP / SL =====
                if (t.Type == "BUY")
                {
                    if (price >= t.TP) { Close(price, "TP"); return; }
                    if (price <= t.SL) { Close(price, "SL"); return; }
                }
                else
                {
                    if (price <= t.TP) { Close(price, "TP"); return; }
                    if (price >= t.SL) { Close(price, "SL"); return; }
                }

                // ===== 3.2 TRAILING STOP =====
                if (t.Type == "BUY")
                {
                    var newSL = t.Entry * (1 + TRAIL_PERCENT / 100);
                    if (price > t.Entry && newSL > t.SL)
                    {
                        t.SL = newSL;
                        LogTrade("TRAIL SL", t);
                    }
                }
                else
                {
                    var newSL = t.Entry * (1 - TRAIL_PERCENT / 100);
                    if (price < t.Entry && newSL < t.SL)
                    {
                        t.SL = newSL;
                        LogTrade("TRAIL SL", t);
                    }
                }

                // ===== 3.3 BE LOGIC =====
                var rrAchieved = Math.Abs(price - t.Entry) / Math.Abs(t.Entry - t.SL);
                if (rrAchieved >= RR_BE)
                {
                    t.SL = t.Entry; // move SL về BE
                    LogTrade("MOVE BE", t);
                }

                // ===== 3.4 LOG CURRENT PRICE =====
                LogRealtimePrice(price, t, btc, eth);
            }
        }

        // ===== CLOSE TRADE =====
        private void Close(decimal price, string reason)
        {
            var t = CurrentTrade;

            t.Exit = price;
            t.IsClosed = true;
            t.CloseTime = DateTime.UtcNow;
            t.CloseReason = reason;

            string result = (t.Type == "BUY" && price > t.Entry) || (t.Type == "SELL" && price < t.Entry) ? "WIN" : "LOSS";

            LogTrade($"CLOSE ({reason})", t, result);
            AnalyzeTrade(t);
        }

        // ===== LOG METHODS =====
        private void LogTrade(string stage, PaperTrade t, string result = "")
        {
            string log = $"{DateTime.Now},{stage},{t.Type},{t.Entry},{t.SL},{t.TP},{t.Exit},{result},{t.CloseReason}";
            Console.WriteLine(log);
            File.AppendAllText("log.csv", log + "\n");
        }

        private void LogPending(string stage, TradeSignal s)
        {
            string log = $"{DateTime.Now},{stage},{s.Type},{s.EntryZoneLow},{s.EntryZoneHigh},{s.SL},{s.TP}";
            Console.WriteLine(log);
            File.AppendAllText("log.csv", log + "\n");
        }

        private void LogRealtimePrice(decimal price, PaperTrade t, List<Candle> btc, List<Candle> eth)
        {
            string smt = "";
            string sweep = "";

            if (btc != null && eth != null)
            {
                bool smtBull = SMCService.BullishSMT(btc, eth);
                bool smtBear = SMCService.BearishSMT(btc, eth);
                smt = $"SMT Bull:{smtBull} Bear:{smtBear}";

                bool sweepLow = SMCService.SweepLow(btc);
                bool sweepHigh = SMCService.SweepHigh(btc);
                sweep = $"Sweep Low:{sweepLow} High:{sweepHigh}";
            }

            string log = $"{DateTime.Now},PRICE_UPDATE,{price},{smt},{sweep}";
            Console.WriteLine(log);
            File.AppendAllText("log.csv", log + "\n");
        }

        // ===== ANALYSIS ONLY =====
        private void AnalyzeTrade(PaperTrade t)
        {
            var analysis = new TradeAnalysis
            {
                Spread = GetSpread(),
                Trend = GetTrend(),
                Volume = GetVolume(),
                Session = GetSession()
            };

            string reason = "UNKNOWN";
            if (analysis.Spread > 0.5m) reason = "HIGH_SPREAD";
            else if (analysis.Trend < 0) reason = "AGAINST_TREND";
            else if (analysis.Volume < 800) reason = "LOW_VOLUME";
            else if (analysis.Session == "ASIA") reason = "BAD_SESSION";

            Console.WriteLine($"ANALYSIS: {reason}");
            File.AppendAllText("log_ai.csv",
                $"{analysis.Spread},{analysis.Trend},{analysis.Volume},{analysis.Session},{reason}\n");
        }

        // ===== MOCK =====
        private decimal GetSpread() => 0.2m;
        private int GetTrend() => 1;
        private decimal GetVolume() => 1000;
        private string GetSession()
        {
            var h = DateTime.UtcNow.Hour;
            if (h >= 7 && h <= 10) return "LONDON";
            if (h >= 13 && h <= 16) return "NY";
            return "ASIA";
        }
    }
}
