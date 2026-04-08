using BotTr.Model;
using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using System.Threading.Tasks;

namespace BotTr.Service
{
    public static class OBService
    {
        public static (decimal low, decimal high)? GetBullishOB(List<Candle> c)
        {
            int i = c.Count - 2;

            for (int j = i - 1; j >= i - 6; j--)
            {
                // tìm nến giảm trước BOS
                if (c[j].Close < c[j].Open)
                {
                    return (c[j].Low, c[j].High);
                }
            }

            return null;
        }

        public static (decimal low, decimal high)? GetBearishOB(List<Candle> c)
        {
            int i = c.Count - 2;

            for (int j = i - 1; j >= i - 6; j--)
            {
                // tìm nến tăng trước BOS
                if (c[j].Close > c[j].Open)
                {
                    return (c[j].Low, c[j].High);
                }
            }

            return null;
        }
    }
}
