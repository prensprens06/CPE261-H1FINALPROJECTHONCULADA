using System;

namespace PalitonBeach
{
    public class Rates
    {
        public decimal ChildFee 
        { 
            get; 
            set; 
        }
        public decimal AdultFee 
        { 
            get; 
            set; 
        }
        public decimal SeniorFee 
        { 
            get; 
            set; 
        }
        public decimal PwdFee 
        { 
            get; 
            set; 
        }

        public decimal SmallCottageRate 
        { 
            get; 
            set; 
        }
        public decimal BigCottageRate 
        { 
            get; 
            set; 
        }
        public decimal KayakRate 
        { 
            get; 
            set; 
        }
        public decimal LifeJacketRate 
        { 
            get; 
            set; 
        }
        public decimal BananaBoatRate 
        { 
            get; 
            set; 
        }

        public decimal DiscountPercent 
        { 
            get; 
            set; 
        }

        public Rates()
        {
            ChildFee = 15m;
            AdultFee = 20m;
            SeniorFee = 10m;
            PwdFee = 10m;

            SmallCottageRate = 200m;
            BigCottageRate = 500m;
            KayakRate = 150m;
            LifeJacketRate = 30m;
            BananaBoatRate = 200m;

            DiscountPercent = 20m;
        }

        public decimal GetEntranceFee(string category)
        {
            if (category == "Child")
            {
                return ChildFee;
            }

            if (category == "Regular/Adult")
            {
                return AdultFee;
            }

            if (category == "Senior")
            {
                return SeniorFee;
            }

            if (category == "PWD")
            {
                return PwdFee;
            }

            return 0m;   
        }

        public decimal GetServiceRate(ItemType item)
        {
            if (item == ItemType.CottageSmall)
            {
                return SmallCottageRate;
            }

            if (item == ItemType.CottageBig)
            {
                return BigCottageRate;
            }

            if (item == ItemType.Kayak)
            {
                return KayakRate;
            }

            if (item == ItemType.LifeJacket)
            {
                return LifeJacketRate;
            }

            return BananaBoatRate;
        }
    }
}
