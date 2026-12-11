using System;
namespace PalitonBeach
{
    public class CustomRentalService : Service
    {
        public int Units { get; private set; }
        public string RateBasis { get; private set; }
        public CustomRentalService(string name, ItemType item, decimal rate, int quantity, int units, string basis)
            : base(name, item, rate, quantity)
        {
            Units = Math.Max(1, units);
            RateBasis = basis;
        }
        public override decimal ComputePrice() => UnitRate * Quantity * Units;
        public override string Describe() => Name + " x" + Quantity + " (" + RateBasis + (RateBasis == "Per Hour" ? ", " + Units + " hr" : "") + ")";
    }
}
