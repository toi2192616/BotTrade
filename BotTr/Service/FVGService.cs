using BotTr.Model;
using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using System.Threading.Tasks;

namespace BotTr.Service
{
    public static class FVGService
    {
        public static (decimal low, decimal high)? GetBullishFVG(List<Candle> c)
        {
            int i = c.Count - 2;

            var c1 = c[i - 2];
            var c2 = c[i - 1];
            var c3 = c[i];

            if (c1.High < c3.Low)
            {
                return (c1.High, c3.Low);
            }

            return null;
        }

        public static (decimal low, decimal high)? GetBearishFVG(List<Candle> c)
        {
            int i = c.Count - 2;

            var c1 = c[i - 2];
            var c2 = c[i - 1];
            var c3 = c[i];

            if (c1.Low > c3.High)
            {
                return (c3.High, c1.Low);
            }

            return null;
        }
    }
}
