using System;

namespace PalitonBeach
{
    public class Rental
    {
        public Rental(int id, string receiptNo, ItemType item, int quantity, string renterName, DateTime date)
        {
            Id = id;
            ReceiptNo = receiptNo;
            Item = item;
            Quantity = quantity;
            RenterName = renterName;
            Date = date;
            LastUpdate = "";
            UpdatedBy = "";
        }

        public int Id { get; private set; }
        public string ReceiptNo { get; private set; }
        public ItemType Item { get; private set; }
        public int Quantity { get; private set; }
        public string RenterName { get; private set; }
        public DateTime Date { get; private set; }

        public bool IsCancelled { get; set; }

        public int ReturnedQty { get; set; }
        public int LostQty { get; set; }
        public int DamagedQty { get; set; }
        public string LastUpdate { get; set; }
        public string UpdatedBy { get; set; }

        public int Outstanding
        {
            get { return IsCancelled ? 0 : Quantity - ReturnedQty - LostQty; }
        }

        public bool IsCottage
        {
            get { return Item == ItemType.CottageSmall || Item == ItemType.CottageBig; }
        }

        public string Status
        {
            get
            {
                if (IsCancelled) return "Cancelled";
                if (Outstanding > 0)
                {
                    if (ReturnedQty > 0) return "Partially Returned";
                    return "Rented";
                }
                if (LostQty == Quantity) return "Lost";
                if (LostQty > 0) return "Returned with Lost Item";
                return "Returned";
            }
        }

        public void LogReturn(int qty, string by)
        {
            if (qty < 0 || qty > Outstanding)
                throw new ArgumentException("Returned quantity cannot be more than the quantity still out.");
            ReturnedQty += qty;
            Touch(by);
        }

        public void LogLost(int qty, string by)
        {
            if (IsCottage)
                throw new ArgumentException("Cottages cannot be logged as Lost.");
            if (qty < 0 || qty > Outstanding)
                throw new ArgumentException("Lost quantity cannot be more than the quantity still out.");
            LostQty += qty;
            Touch(by);
        }

        private void Touch(string by)
        {
            LastUpdate = DateTime.Now.ToString("yyyy-MM-dd HH:mm");
            UpdatedBy = by;
        }
    }
}
