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

                Console.WriteLine($"OPEN {s.Type} @ {s.Entry} | SL={s.SL} TP={s.TP}");
            }
        }

        public void SetPending(TradeSignal signal)
        {
            lock (_lock)
            {
                if (CurrentTrade != null && !CurrentTrade.IsClosed)
                    return;

                PendingSignal = signal;

                Console.WriteLine($"WAIT {signal.Type} | Zone: {signal.EntryZoneLow} - {signal.EntryZoneHigh}");
            }
        }

        // ===== UPDATE PRICE (REALTIME) =====
        public void UpdatePrice(decimal price)
        {
            // ===== TIMEOUT SIGNAL =====
            double timeoutMinutes = 5 * 2; // 2 cây nến M5
            if (PendingSignal != null
                && (DateTime.UtcNow - PendingTime).TotalMinutes > timeoutMinutes)
            {
                Console.WriteLine("PENDING EXPIRED");
                PendingSignal = null;
            }

            lock (_lock)
            {
                // ===== 1. CHECK ENTRY ZONE =====
                if (PendingSignal != null && (CurrentTrade == null || CurrentTrade.IsClosed))
                {
                    var s = PendingSignal;

                    // BUY
                    if (s.Type == "WAIT_BUY"
                        && price >= s.EntryZoneLow
                        && price <= s.EntryZoneHigh)
                    {
                        Console.WriteLine($"ENTRY BUY @ {price}");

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
                    if (s.Type == "WAIT_SELL"
                        && price <= s.EntryZoneHigh
                        && price >= s.EntryZoneLow)
                    {
                        Console.WriteLine($"ENTRY SELL @ {price}");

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

                // ===== 2. UPDATE TRADE =====
                if (CurrentTrade == null || CurrentTrade.IsClosed)
                    return;

                var t = CurrentTrade;

                // TP / SL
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

                // BE + trailing giữ nguyên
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

            // ===== RESULT =====
            string result;
            if (t.Type == "BUY")
                result = price > t.Entry ? "WIN" : "LOSS";
            else
                result = price < t.Entry ? "WIN" : "LOSS";

            Console.WriteLine($"CLOSE {t.Type} @ {price} => {result} ({reason})");

            // ===== LOG =====
            File.AppendAllText("log.csv",
                $"{DateTime.Now},{t.Type},{t.Entry},{t.Exit},{result},{reason}\n");

            // ===== ANALYSIS =====
            AnalyzeTrade(t);
        }

        // ===== ANALYSIS ONLY (KHÔNG ẢNH HƯỞNG TRADE) =====
        private void AnalyzeTrade(PaperTrade t)
        {
            // TODO: bạn thay bằng data thật từ SMCService
            var analysis = new TradeAnalysis
            {
                Spread = GetSpread(),
                Trend = GetTrend(),
                Volume = GetVolume(),
                Session = GetSession()
            };

            string reason = "UNKNOWN";

            if (analysis.Spread > 0.5m)
                reason = "HIGH_SPREAD";
            else if (analysis.Trend < 0)
                reason = "AGAINST_TREND";
            else if (analysis.Volume < 800)
                reason = "LOW_VOLUME";
            else if (analysis.Session == "ASIA")
                reason = "BAD_SESSION";

            Console.WriteLine($"ANALYSIS: {reason}");

            // log riêng để train AI sau
            File.AppendAllText("log_ai.csv",
                $"{analysis.Spread},{analysis.Trend},{analysis.Volume},{analysis.Session},{reason}\n");
        }

        // ===== MOCK (SAU THAY DATA THẬT) =====
        private decimal GetSpread() => 0.2m;
        private int GetTrend() => 1; // 1 up, -1 down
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
