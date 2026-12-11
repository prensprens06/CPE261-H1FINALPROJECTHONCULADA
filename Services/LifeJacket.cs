using System;

namespace PalitonBeach
{
    public class LifeJacket : Service
    {
        private int _hours;

        public LifeJacket(Rates rates, int quantity, int hours): base("Life Jacket", ItemType.LifeJacket, rates.GetServiceRate(ItemType.LifeJacket), quantity)
        {
            Hours = hours;
        }

        public int Hours
        {
            get { return _hours; }
            set
            {
                if (value < 1 || value > 24)
                    throw new ArgumentException("Hours must be from 1 to 24.");
                _hours = value;
            }
        }

        public override decimal ComputePrice()
        {
            return UnitRate * Quantity * Hours;
        }

        public override string Describe()
        {
            return Name + " x" + Quantity + " (" + Hours + " hr)";
        }
    }
}
