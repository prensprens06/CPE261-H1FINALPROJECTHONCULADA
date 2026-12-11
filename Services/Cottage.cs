using System;

namespace PalitonBeach
{
    public class Cottage : Service
    {
        public Cottage(Rates rates, ItemType item, int quantity): base(Inventory.ItemName(item), item, rates.GetServiceRate(item), quantity)
        {
        }

        public override decimal ComputePrice()
        {
            return UnitRate * Quantity;
        }

        public override string Describe()
        {
            return Name + " x" + Quantity + " (whole day)";
        }
    }
}
