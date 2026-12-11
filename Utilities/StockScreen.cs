using System;
using Spectre.Console;

namespace PalitonBeach
{
    public static class StockScreen
    {
        public static void Show(DataStore store)
        {
            ShowTable(store);

            Console.WriteLine();
            Console.WriteLine("Rentals not yet fully returned:");
            Console.WriteLine();
            if (PrintRentals(store, "", true) == 0)
                Console.WriteLine("  (none)");
        }

        public static void ShowTable(DataStore store, bool lostItemsView = false)
        {
            var table = new Spectre.Console.Table() { Border = Spectre.Console.TableBorder.Rounded };
            table.Title = new Spectre.Console.TableTitle("PALITON BEACH - INVENTORY");
            table.AddColumn("Item");
            table.AddColumn("Total");
            table.AddColumn("Rented");
            table.AddColumn("Under Maintenance");
            table.AddColumn("Lost");
            table.AddColumn("Available");
            table.AddColumn("Status");
            for (int i = 0; i < Inventory.ItemCount; i++)
            {
                ItemType item = (ItemType)i;
                string status = store.Inventory.Available(item) == 0 ? "UNAVAILABLE"
                    : store.Inventory.IsLow(item) ? "LOW STOCK" : "AVAILABLE";
                table.AddRow(Inventory.ItemName(item),
                    store.Inventory.Total(item).ToString(),
                    store.Inventory.Out(item).ToString(),
                    store.Inventory.Maintenance(item).ToString(),
                    (item == ItemType.CottageSmall || item == ItemType.CottageBig)
                        ? "N/A" : store.Inventory.Lost(item).ToString(),
                    store.Inventory.Available(item).ToString(), status);
            }
            Spectre.Console.AnsiConsole.Write(table);

        }

        public static int PrintRentals(DataStore store, string receipt, bool onlyOpen, DateTime? date = null, int year = 0, int month = 0, string renterName = "", string tellerName = "")
        {
            var table = new Spectre.Console.Table { Border = Spectre.Console.TableBorder.Rounded };
            table.Title = new Spectre.Console.TableTitle("RENTAL RECORDS");
            foreach (string column in new[] { "ID", "Receipt", "Item", "Renter", "Qty", "Returned", "Damaged", "Lost", "Status" })
                table.AddColumn(column);
            int shown = 0;
            for (int i = 0; i < store.RentalCount; i++)
            {
                Rental r = store.Rentals[i];
                if (onlyOpen && r.Outstanding == 0) continue;
                if (receipt != "" && !r.ReceiptNo.Equals(receipt, StringComparison.OrdinalIgnoreCase)) continue;
                if (date.HasValue && r.Date.Date != date.Value.Date) continue;
                if (year != 0 && (r.Date.Year != year || r.Date.Month != month)) continue;
                if (renterName.Length > 0 && (r.RenterName ?? "").IndexOf(renterName, StringComparison.OrdinalIgnoreCase) < 0) continue;
                if (tellerName.Length > 0)
                {
                    Transaction transaction = store.FindTransaction(r.ReceiptNo);
                    if (transaction == null || (transaction.ProcessedBy ?? "").IndexOf(tellerName, StringComparison.OrdinalIgnoreCase) < 0) continue;
                }
                table.AddRow(Spectre.Console.Markup.Escape(r.Id.ToString()),
                    Spectre.Console.Markup.Escape(r.ReceiptNo),
                    Spectre.Console.Markup.Escape(Inventory.ItemName(r.Item)),
                    Spectre.Console.Markup.Escape(r.RenterName ?? ""),
                    r.Quantity.ToString(), r.ReturnedQty.ToString(), r.DamagedQty.ToString(), r.LostQty.ToString(),
                    Spectre.Console.Markup.Escape(r.Status.ToString()));
                shown++;
            }
            if (shown > 0)
            {
                Spectre.Console.AnsiConsole.Write(table);
            }
            return shown;
        }
    }
}
