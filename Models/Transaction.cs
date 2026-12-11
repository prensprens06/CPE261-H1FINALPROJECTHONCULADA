using System;

namespace PalitonBeach
{
    public class Transaction
    {
        public const int MaxVisitors = 50;
        public const int MaxServices = 20;

        public Transaction(DateTime date, string username, string role, string type)
        {
            Date = date;
            Username = username;
            Role = role;
            Type = type;      
            Visitors = new Visitor[MaxVisitors];
            Services = new Service[MaxServices];
        }

        public string ProcessedBy { get; set; }
        public string ReceiptNo { get; set; }
        public bool IsVoided { get; set; }
        public string VoidReason { get; set; } = "";
        public string VoidedBy { get; set; } = "";
        public string VoidedAt { get; set; } = "";
        public DateTime Date { get; private set; }
        public string Username { get; private set; }
        public string Role { get; private set; }
        public string Type { get; private set; }
        public Payment Payment { get; set; }

        public Visitor[] Visitors { get; private set; }
        public int VisitorCount { get; private set; }
        public Service[] Services { get; private set; }
        public int ServiceCount { get; private set; }

        public void AddVisitor(Visitor v)
        {
            Visitors[VisitorCount] = v;
            VisitorCount++;
        }

        public void AddService(Service s)
        {
            Services[ServiceCount] = s;
            ServiceCount++;
        }

        public decimal EntranceTotal
        {
            get
            {
                decimal total = 0m;
                for (int i = 0; i < VisitorCount; i++)
                    total += Visitors[i].FeeCharged;
                return total;
            }
        }

        public decimal ServicesGross
        {
            get
            {
                decimal total = 0m;
                for (int i = 0; i < ServiceCount; i++)
                    total += Services[i].ComputePrice();
                return total;
            }
        }

        public decimal DiscountTotal
        {
            get
            {
                decimal total = 0m;
                for (int i = 0; i < ServiceCount; i++)
                    total += Services[i].DiscountGiven;
                return total;
            }
        }

        public decimal VatAmount
        {
            get
            {
                decimal vat = 0m;
                for (int i = 0; i < VisitorCount; i++)
                {
                    Visitor v = Visitors[i];
                    if (v.Category != "Senior" && v.Category != "PWD")
                        vat += Math.Round(v.FeeCharged * 12m / 112m, 2);
                }
                for (int i = 0; i < ServiceCount; i++)
                {
                    Service s = Services[i];
                    if (s.Eligibility == "None")
                        vat += Math.Round(s.NetPrice * 12m / 112m, 2);
                }
                return vat;
            }
        }

        public decimal VatExclusiveSales { get { return TotalDue - VatAmount; } }

        public decimal TotalDue
        {
            get { return EntranceTotal + ServicesGross - DiscountTotal; }
        }
    }
}
