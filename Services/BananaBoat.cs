using System;

namespace PalitonBeach
{
    public class BananaBoat : Service
    {
        public const int MinRiders = 5;
        public const int MaxRiders = 10;
        public const int MinAge = 7;

        private Rider[] _riders = new Rider[MaxRiders];   
        public BananaBoat(Rates rates)
            : base("Banana Boat Ride", ItemType.BananaBoat, rates.GetServiceRate(ItemType.BananaBoat), 1)
        {
            RiderCount = 0;
        }

        public Rider[] Riders
        {
            get { return _riders; }
        }

        public int RiderCount { get; private set; }

        public override void ApplyDiscount(Rates rates)
        {
            decimal discount = 0m;
            for (int i = 0; i < RiderCount; i++)
                discount += _riders[i].DiscountGiven;
            DiscountGiven = discount;
        }

        public override int StockUnits
        {
            get { return 1; }
        }

        public void AddRider(Rider rider)
        {
            if (RiderCount >= MaxRiders)
                throw new InvalidOperationException("A ride can have at most " + MaxRiders + " riders.");
            _riders[RiderCount] = rider;
            RiderCount++;
            if (RiderCount == 1)
                RenterName = rider.Name;   
        }

        public bool HasValidGroupSize
        {
            get { return RiderCount >= MinRiders && RiderCount <= MaxRiders; }
        }

        public override decimal ComputePrice()
        {
            return UnitRate * RiderCount;
        }

        public override string Describe()
        {
            return Name + " (" + RiderCount + " riders)";
        }
    }
}
