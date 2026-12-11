using System;

namespace PalitonBeach
{
    public static class ReceiptPrinter
    {
        public static void Print(Transaction t)
        {
            Console.WriteLine();
            Console.WriteLine("==============================================================");
            Console.WriteLine("    OFFICIAL RECEIPT - PALITON BEACH, SAN JUAN, SIQUIJOR");
            Console.WriteLine("==============================================================");

            if (t.IsVoided)
                Console.WriteLine("*** VOIDED TRANSACTION - NOT A VALID RECEIPT ***");
            Console.WriteLine("Receipt No. : " + t.ReceiptNo);
            Console.WriteLine("Date / Time : " + t.Date.ToString("yyyy-MM-dd HH:mm:ss"));
            Console.WriteLine("Processed by: " + (string.IsNullOrWhiteSpace(t.ProcessedBy) ? t.Username : t.ProcessedBy));
            Console.WriteLine("--------------------------------------------------------------");

            if (t.VisitorCount > 0)
            {
                Console.WriteLine("ENTRANCE FEES");
                for (int i = 0; i < t.VisitorCount; i++)
                {
                    Visitor v = t.Visitors[i];
                    Console.WriteLine("  " + v.Name + " (" + v.Category + ", age " + v.Age + "): " + ConsoleHelper.Money(v.FeeCharged));
                }
                Console.WriteLine("  Entrance total: " + ConsoleHelper.Money(t.EntranceTotal));
            }

            if (t.ServiceCount > 0)
            {
                Console.WriteLine("SERVICES");
                for (int i = 0; i < t.ServiceCount; i++)
                {
                    Service s = t.Services[i];
                    Console.WriteLine("  " + s.Describe() + ": " + ConsoleHelper.Money(s.ComputePrice()));
                    if (s is BananaBoat boat)
                    {
                        Console.WriteLine("     Riders:");
                        for (int r = 0; r < boat.RiderCount; r++)
                        {
                            Rider rider = boat.Riders[r];
                            if (rider != null)
                                Console.WriteLine("       - " + rider.Name + " (" + rider.Age + " years old)");
                        }
                    }
                    else
                    {
                        Console.WriteLine("     Renter: " + s.RenterName);
                    }
                    if (s.DiscountGiven > 0m)
                        Console.WriteLine("     Discount: -" + ConsoleHelper.Money(s.DiscountGiven));
                }
            }

            Console.WriteLine("--------------------------------------------------------------");
            Console.WriteLine("VAT-exclusive sales: " + ConsoleHelper.Money(t.VatExclusiveSales));
            Console.WriteLine("VAT (12%, included): " + ConsoleHelper.Money(t.VatAmount));
            Console.WriteLine("TOTAL DUE: " + ConsoleHelper.Money(t.TotalDue));
            Console.WriteLine("--------------------------------------------------------------");
            foreach (string line in t.Payment.ReceiptLines())
                Console.WriteLine(line);
            Console.WriteLine("--------------------------------------------------------------");
            if (t.IsVoided)
                Console.WriteLine("VOIDED: " + t.VoidReason + " | By: " + t.VoidedBy);
            else
                Console.WriteLine("Thank you for visiting Paliton Beach!");
        }
    }
}
