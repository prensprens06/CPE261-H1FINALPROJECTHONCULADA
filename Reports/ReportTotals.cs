using System;

namespace PalitonBeach
{
    public class ReportTotals
    {
        public int Transactions;
        public int Infants, Children, Adults, Seniors, Pwds;
        public int Local, Foreign;
        public decimal Entrance, Cottages, Kayaks, LifeJackets, BananaBoats, Discounts, Vat;
        public decimal Cash, GCash, Maya, GrandTotal;
        public int NotReturned, Lost;

        public int TotalVisitors
        {
            get { return Infants + Children + Adults + Seniors + Pwds; }
        }

        public void AddTransaction(Transaction t)
        {
            if (t.IsVoided) return;
            Transactions++;

            for (int i = 0; i < t.VisitorCount; i++)
            {
                Visitor v = t.Visitors[i];
                if (v.Category == "Infant") Infants++;
                else if (v.Category == "Child") Children++;
                else if (v.Category == "Regular/Adult") Adults++;
                else if (v.Category == "Senior") Seniors++;
                else Pwds++;

                if (v.Origin == "Local") Local++;
                else Foreign++;

                Entrance += v.FeeCharged;
            }

            for (int i = 0; i < t.ServiceCount; i++)
            {
                Service s = t.Services[i];
                if (s.Item == ItemType.CottageSmall || s.Item == ItemType.CottageBig) Cottages += s.NetPrice;
                else if (s.Item == ItemType.Kayak) Kayaks += s.NetPrice;
                else if (s.Item == ItemType.LifeJacket) LifeJackets += s.NetPrice;
                else BananaBoats += s.NetPrice;

                Discounts += s.DiscountGiven;
            }

            if (t.Payment.Method == "Cash") Cash += t.TotalDue;
            else if (t.Payment.Method == "GCash") GCash += t.TotalDue;
            else Maya += t.TotalDue;

            GrandTotal += t.TotalDue;
            Vat += t.VatAmount;
        }

        public void AddRental(Rental r)
        {
            NotReturned += r.Outstanding;
            Lost += r.LostQty;
        }
    }
}
