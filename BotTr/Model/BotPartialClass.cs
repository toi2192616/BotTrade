using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using System.Threading.Tasks;

namespace BotTr.Model
{
    public class Candle
    {
        public DateTime Time { get; set; }
        public decimal Open { get; set; }
        public decimal High { get; set; }
        public decimal Low { get; set; }
        public decimal Close { get; set; }
    }

    public class TradeSignal
    {
        public string Type { get; set; }
        public decimal Entry { get; set; }
        public decimal TP { get; set; }
        public decimal SL { get; set; }
        public decimal EntryZoneLow { get; set; }
        public decimal EntryZoneHigh { get; set; }
        public DateTime Time { get; set; }
    }

    public class PaperTrade
    {
        public string Type { get; set; }
        public decimal Entry { get; set; }
        public decimal TP { get; set; }
        public decimal SL { get; set; }

        public bool HitTP { get; set; }
        public bool IsClosed { get; set; }

        public decimal Exit { get; set; }

        public DateTime OpenTime { get; set; }
        public DateTime CloseTime { get; set; }
        public bool IsBreakEven { get; set; }
        public string CloseReason { get; set; }

    }

    public class TradeAnalysis
    {
        public decimal Spread { get; set; }
        public int Trend { get; set; }
        public decimal Volume { get; set; }
        public string Session { get; set; }
    }

    public class TradeAnalysisData
    {
        public float Rsi { get; set; }
        public float Volume { get; set; }
        public float Spread { get; set; }
        public float Trend { get; set; }

        public string Label { get; set; } // Reason SL
    }

    public class Prediction
    {
        public string PredictedLabel { get; set; }
    }
}
