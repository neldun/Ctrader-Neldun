// ---------------------------------------------------------------------------------------------------------
//
//    This code is a cTrader Algo API example.
//
//    This cBot is intended to be used as a sample and does not guarantee any particular outcome or
//    profit of any kind. Use it at your own risk.
//
//    All changes to this file might be lost on the next application update.
//    If you want to modify this file, please use the "Duplicate" functionality to make a copy.
//
//    El Candle Scalper cBot ejecuta operaciones rápidas basadas en velas con cuerpo dominante y mechas
//    reducidas. Cuando una vela alcista o bajista cumple con los parámetros configurables de cuerpo/recorrido,
//    mecha y filtro de spread, el robot abre una posición en la dirección de esa vela con un stop loss y
//    take profit definidos para un enfoque de scalping.
//
// ---------------------------------------------------------------------------------------------------------

using cAlgo.API;

namespace cAlgo
{
    // Define the cBot attributes, such as TimeZone, AccessRights and its ability to add indicators.
    [Robot(TimeZone = TimeZones.UTC, AccessRights = AccessRights.None)]
    public class CandleScalpercBot : Robot
    {
        // Define input parameters for the cBot.
        [Parameter("Quantity (Lots)", Group = "Volume", DefaultValue = 1, MinValue = 0.01, Step = 0.01)]
        public double Quantity { get; set; }  // Trade quantity in lots.

        [Parameter("Stop Loss (pips)", Group = "Protection", DefaultValue = 12, MinValue = 1)]
        public int StopLossInPips { get; set; }  // Stop loss in pips.

        [Parameter("Take Profit (pips)", Group = "Protection", DefaultValue = 8, MinValue = 1)]
        public int TakeProfitInPips { get; set; }  // Take profit in pips.

        [Parameter("Min Candle Body (pips)", Group = "Price Action", DefaultValue = 5.0, MinValue = 0.5)]
        public double MinimumBodyInPips { get; set; }  // Minimum candle body size in pips.

        [Parameter("Body-to-Range Ratio", Group = "Price Action", DefaultValue = 0.65, MinValue = 0.1, MaxValue = 1.0)]
        public double BodyToRangeRatio { get; set; }  // Minimum percentage of the candle covered by the body.

        [Parameter("Max Wick % of Range", Group = "Price Action", DefaultValue = 0.25, MinValue = 0.0, MaxValue = 1.0)]
        public double MaxWickPercent { get; set; }  // Maximum wick size allowed as a percentage of the range.

        [Parameter("Spread Filter (pips)", Group = "Filters", DefaultValue = 2.0, MinValue = 0.0)]
        public double MaxSpreadInPips { get; set; }  // Maximum spread allowed to open a trade.

        [Parameter("Cooldown (bars)", Group = "Filters", DefaultValue = 1, MinValue = 0, MaxValue = 20)]
        public int CooldownBars { get; set; }  // Number of bars to wait between entries.

        private const string Label = "Candle Scalper cBot"; // Label used to identify positions.
        private int _cooldownCounter;  // Countdown to enforce the cooldown between trades.

        // This method is called on each new bar.
        protected override void OnBar()
        {
            if (_cooldownCounter > 0)
            {
                _cooldownCounter--;
                return;  // Respect cooldown after a trade.
            }

            // Filter out trades when spread is higher than allowed.
            if (Symbol.Spread / Symbol.PipSize > MaxSpreadInPips)
                return;

            var signalBar = Bars.Last(1);

            var bodyPips = Math.Abs(signalBar.Close - signalBar.Open) / Symbol.PipSize;
            var rangePips = (signalBar.High - signalBar.Low) / Symbol.PipSize;

            // Validate candle strength and structure.
            if (rangePips <= 0 || bodyPips < MinimumBodyInPips)
                return;

            var bodyShare = bodyPips / rangePips;
            var upperWick = (signalBar.High - Math.Max(signalBar.Close, signalBar.Open)) / Symbol.PipSize;
            var lowerWick = (Math.Min(signalBar.Close, signalBar.Open) - signalBar.Low) / Symbol.PipSize;

            if (bodyShare < BodyToRangeRatio)
                return;  // Body is too small relative to the range.

            if (upperWick > rangePips * MaxWickPercent || lowerWick > rangePips * MaxWickPercent)
                return;  // Candle wicks are too large for a clean scalping setup.

            var tradeType = signalBar.Close > signalBar.Open ? TradeType.Buy : TradeType.Sell;

            // Close any opposite positions before entering a new one.
            CloseOppositePositions(tradeType);

            // Avoid duplicate positions in the same direction.
            if (Positions.Find(Label, SymbolName, tradeType) != null)
                return;

            var volumeInUnits = Symbol.QuantityToVolumeInUnits(Quantity);
            ExecuteMarketOrder(tradeType, SymbolName, volumeInUnits, Label, StopLossInPips, TakeProfitInPips);

            _cooldownCounter = CooldownBars;  // Reset cooldown after opening a position.
        }

        // Close any positions that are in the opposite direction to the intended trade.
        private void CloseOppositePositions(TradeType tradeType)
        {
            var oppositeType = tradeType == TradeType.Buy ? TradeType.Sell : TradeType.Buy;

            foreach (var position in Positions.FindAll(Label, SymbolName, oppositeType))
            {
                ClosePosition(position);
            }
        }
    }
}
