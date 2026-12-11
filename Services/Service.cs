using System;

namespace PalitonBeach
{
    public abstract class Service
    {
        private int _quantity;

        protected Service(string name, ItemType item, decimal unitRate, int quantity)
        {
            Name = name;
            Item = item;
            UnitRate = unitRate;
            Quantity = quantity;
            RenterName = "";
            Eligibility = "None";
            IdNumber = "";
        }

        public string Name { get; private set; }
        public ItemType Item { get; private set; }
        public decimal UnitRate { get; set; }
        public string RenterName { get; set; }
        public string Eligibility { get; set; }   
        public string IdNumber { get; set; }
        public decimal DiscountGiven { get; set; }

        public int Quantity
        {
            get { return _quantity; }
            protected set
            {
                if (value <= 0)
                    throw new ArgumentException("Quantity must be at least 1.");
                _quantity = value;
            }
        }

      
        public virtual int StockUnits
        {
            get { return Quantity; }
        }

        
        public abstract decimal ComputePrice();
        public abstract string Describe();

        
        public virtual void ApplyDiscount(Rates rates)
        {
            if (Eligibility == "None")
                DiscountGiven = 0m;
            else
                DiscountGiven = Math.Round((ComputePrice() / 1.12m) * rates.DiscountPercent / 100m, 2) + Math.Round(ComputePrice() * 12m / 112m, 2);
        }

        public decimal NetPrice
        {
            get { return ComputePrice() - DiscountGiven; }
        }
    }
}
