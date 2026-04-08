using System;
using System.Threading.Tasks;
using Binance.Net.Enums;
using BotTr.Service;

namespace BotTr
{
    class Program
    {
        static async Task Main()
        {
            while (true)
            {
                try
                {
                    await RunBot();

                }
                catch (Exception ex)
                {
                    Console.WriteLine($"CRASH: {ex.Message}");
                }
                await Task.Delay(5000);
            }
        }

        static async Task RunBot()
        {
            DateTime lastCandleTime = DateTime.MinValue;

            var engine = new TradeEngine();
            var binance = new BinanceService();

            // ===== REALTIME PRICE =====
            _ = Task.Run(() => binance.SubscribeWithReconnect("BTCUSDT", price =>
            {
                engine.UpdatePrice(price);
            }));

            // ===== LOOP M5 =====
            while (true)
            {
                var btc = await binance.GetFuturesCandles("BTCUSDT", KlineInterval.FiveMinutes);
                var eth = await binance.GetFuturesCandles("ETHUSDT", KlineInterval.FiveMinutes);

                var btcLastClosed = btc[^2];
                var ethLastClosed = eth[^2];

                // ===== SYNC TIME =====
                if (btcLastClosed.Time != ethLastClosed.Time)
                {
                    await Task.Delay(1000);
                    continue;
                }

                // ===== CHỈ CHẠY KHI CÓ NẾN MỚI =====
                if (btcLastClosed.Time != lastCandleTime)
                {
                    var h1Btc = await binance.GetFuturesCandles("BTCUSDT", KlineInterval.OneHour);
                    lastCandleTime = btcLastClosed.Time;

                    Console.WriteLine($"\n=== NEW M5: {lastCandleTime.ToLocalTime() } ===");

                    // =========================
                    // 🧠 PHASE 1: SETUP
                    // =========================
                    var setup = StrategyService.Check(btc, eth, h1Btc);

                    if (setup != null)
                    {
                        Console.WriteLine($"SETUP: {setup.Type}");

                        engine.PendingSetup = setup;
                        engine.PendingTime = DateTime.UtcNow;
                    }

                    // =========================
                    // ⚡ PHASE 2: CONFIRM ENTRY
                    // =========================
                    if (engine.PendingSetup != null)
                    {
                        // ⏱ timeout (quan trọng)
                        if ((DateTime.UtcNow - engine.PendingTime).TotalMinutes > 30)
                        {
                            Console.WriteLine("❌ Pending expired");
                            engine.PendingSetup = null;
                        }
                        else
                        {
                            var entry = StrategyService.ConfirmEntry(btc, engine.PendingSetup);

                            if (entry != null)
                            {
                                Console.WriteLine($"🎯 ENTRY READY: {entry.Type}");

                                engine.SetPending(entry);
                                engine.PendingSetup = null;
                            }
                        }
                    }
                }

                await Task.Delay(1000);
            }
        }
    }
}
