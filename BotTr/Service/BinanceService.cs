using Binance.Net.Clients;
using Binance.Net.Enums;
using BotTr.Model;
using CryptoExchange.Net.Objects;
using System;
using System.Collections.Generic;
using System.Linq;
using System.Threading.Tasks;

public class BinanceService
{
    private readonly BinanceRestClient _client;
    private readonly BinanceSocketClient _socket;

    public BinanceService()
    {
        _client = new BinanceRestClient();
        _socket = new BinanceSocketClient();
    }

    // =========================
    // 📊 LẤY NẾN FUTURES 5M
    // =========================
    public async Task<List<Candle>> GetFuturesCandles(string symbol, KlineInterval time)
    {
        var res = await _client.UsdFuturesApi.ExchangeData.GetKlinesAsync(
            symbol,
            time,
            limit: 100);

        if (!res.Success)
        {
            Console.WriteLine($"ERROR GetCandles: {res.Error}");
            return new List<Candle>();
        }

        return res.Data.Select(k => new Candle
        {
            Time = k.OpenTime,
            Open = k.OpenPrice,
            High = k.HighPrice,
            Low = k.LowPrice,
            Close = k.ClosePrice
        }).ToList();
    }

    // =========================
    // ⚡ REALTIME PRICE (TRADE)
    // =========================
    public async Task SubscribePrice(string symbol, Action<decimal> onPrice)
    {
        var sub = await _socket.UsdFuturesApi.ExchangeData
            .SubscribeToTradeUpdatesAsync(symbol, data =>
            {
                var price = data.Data.Price;
                onPrice(price);
            });

        if (!sub.Success)
        {
            Console.WriteLine($"ERROR SubscribePrice: {sub.Error}");
        }
    }

    // =========================
    // ⚡ MARK PRICE (ổn định hơn)
    // =========================
    public async Task SubscribeMarkPrice(string symbol, Action<decimal> onPrice)
    {
        var sub = await _socket.UsdFuturesApi.ExchangeData
            .SubscribeToMarkPriceUpdatesAsync(
            symbol,
            1000,
            data =>
            {
                var price = data.Data.MarkPrice;
                onPrice(price);
            });

        if (!sub.Success)
        {
            Console.WriteLine($"ERROR SubscribeMarkPrice: {sub.Error}");
        }
    }

    // =========================
    // 🔁 AUTO RECONNECT (QUAN TRỌNG)
    // =========================
    public async Task SubscribeWithReconnect(string symbol, Action<decimal> onPrice)
    {
        while (true)
        {
            try
            {
                Console.WriteLine("Connecting WS...");

                await SubscribePrice(symbol, onPrice);

                // giữ connection sống
                await Task.Delay(-1);
            }
            catch (Exception ex)
            {
                Console.WriteLine($"WS ERROR: {ex.Message}");
                Console.WriteLine("Reconnecting in 5s...");
                await Task.Delay(5000);
            }
        }
    }
}