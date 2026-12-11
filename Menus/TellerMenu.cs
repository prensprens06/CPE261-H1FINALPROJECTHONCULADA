using System;
using Spectre.Console;

namespace PalitonBeach
{
    public class TellerMenu
    {
        private DataStore _store;
        private Account _user;

        public TellerMenu(DataStore store, Account user)
        {
            _store = store;
            _user = user;
        }

        private void LogAction(string action, string details)
        {
            try
            {
                string folder = System.IO.Path.Combine(AppDomain.CurrentDomain.BaseDirectory, "data");
                System.IO.Directory.CreateDirectory(folder);
                string path = System.IO.Path.Combine(folder, "teller_activity_log.csv");
                bool newFile = !System.IO.File.Exists(path) || new System.IO.FileInfo(path).Length == 0;
                using (var writer = new System.IO.StreamWriter(path, true, System.Text.Encoding.UTF8))
                {
                    if (newFile) writer.WriteLine("DateTime,TellerName,Action,Details");
                    writer.WriteLine(Csv(DateTime.Now.ToString("yyyy-MM-dd HH:mm:ss")) + "," +
                        Csv(string.IsNullOrWhiteSpace(_user.FullName) ? _user.Username : _user.FullName) + "," + Csv(action) + "," + Csv(details));
                }
            }
            catch (Exception ex)
            {
                ConsoleHelper.Error("Action saved, but teller activity log failed: " + ex.Message);
            }
        }

        private static string Csv(string value)
        {
            return "\"" + (value ?? "").Replace("\"", "\"\"").Replace("\r", " ").Replace("\n", " ") + "\"";
        }

        private static void ClearScreenAndScrollback()
        {
            Console.Clear();
            try
            {
                Console.Write("\x1b[3J\x1b[H\x1b[2J");
            }
            catch
            {
            }
        }

        public void Run()
        {
            while (true)
            {
                ClearScreenAndScrollback();
                _store.Refresh();
                Console.WriteLine();
                ConsoleHelper.Header("TELLER MENU");

                Console.WriteLine("  1. Transaction");
                Console.WriteLine("  2. Inventory");
                Console.WriteLine("  3. Logout");
                Console.WriteLine();
                int choice = ConsoleHelper.ReadInt("Choose (1-3): ", 1, 3);

                if (choice == 1) TransactionMenu();
                else if (choice == 2) InventoryMenu();
                else return;

            }
        }

        private void TransactionMenu()
        {
            ClearScreenAndScrollback();
            Console.WriteLine();
            ConsoleHelper.Header("TRANSACTION - PALITON BEACH");

            Console.WriteLine("  1. Entrance Fee");
            Console.WriteLine("  2. Services");
            Console.WriteLine("  0. Back");
            Console.WriteLine();
            int choice = ConsoleHelper.ReadInt("Choose (0-2): ", 0, 2);

            if (choice != 0 && !_store.HasRoom)
            {
                ConsoleHelper.Error("The record storage is full. Please ask the admin.");
                ConsoleHelper.Pause();
                return;
            }

            if (choice == 1) EntranceFee();
            else if (choice == 2) Services();
        }

        private void ShowSection(string title, string subtitle)
        {
            Console.WriteLine();
            ConsoleHelper.Header(title);
            if (subtitle != "") Console.WriteLine(subtitle);
            Console.WriteLine();
        }

        private void ShowTransactionSummary(Transaction txn)
        {
            const int descriptionWidth = 42;
            const int amountWidth = 16;
            Console.WriteLine();
            ConsoleHelper.Header("TRANSACTION SUMMARY");
            Console.WriteLine();
            Console.WriteLine("Description".PadRight(descriptionWidth) + "Amount".PadLeft(amountWidth));
            Console.WriteLine(new string('-', descriptionWidth + amountWidth));

            for (int i = 0; i < txn.VisitorCount; i++)
            {
                Visitor v = txn.Visitors[i];
                PrintSummaryLine(v.Name + " (" + v.Category + ")", ConsoleHelper.Money(v.FeeCharged), descriptionWidth, amountWidth);
            }
            for (int i = 0; i < txn.ServiceCount; i++)
            {
                Service service = txn.Services[i];
                PrintSummaryLine(service.Describe(), ConsoleHelper.Money(service.NetPrice), descriptionWidth, amountWidth);
            }
            if (txn.ServiceCount > 0)
                PrintSummaryLine("Discounts", "-" + ConsoleHelper.Money(txn.DiscountTotal), descriptionWidth, amountWidth);

            Console.WriteLine(new string('-', descriptionWidth + amountWidth));
            PrintSummaryLine("TOTAL DUE", ConsoleHelper.Money(txn.TotalDue), descriptionWidth, amountWidth);
            Console.WriteLine();
        }

        private void PrintSummaryLine(string description, string amount, int descriptionWidth, int amountWidth)
        {
            int textWidth = descriptionWidth - 2;
            while (description.Length > textWidth)
            {
                int split = description.LastIndexOf(' ', textWidth);
                if (split <= 0) split = textWidth;
                Console.WriteLine(description.Substring(0, split));
                description = description.Substring(split).TrimStart();
            }
            Console.WriteLine(description.PadRight(descriptionWidth) + amount.PadLeft(amountWidth));
        }

        private void EntranceFee()
        {
            ClearScreenAndScrollback();
            Transaction txn = new Transaction(DateTime.Now, _user.Username, _user.Role, "EntranceFee");
            txn.ProcessedBy = string.IsNullOrWhiteSpace(_user.FullName) ? _user.Username : _user.FullName;
            Console.WriteLine();
            Console.WriteLine("Date/Time: " + txn.Date.ToString("yyyy-MM-dd HH:mm"));
            Console.WriteLine();

            bool addMore = true;
            while (addMore)
            {
                Visitor v = ReadVisitor();
                txn.AddVisitor(v);

                string fee = ConsoleHelper.Money(v.FeeCharged);
                if (v.FeeCharged == 0m) fee = "FREE";
                ShowSection("VISITOR CLASSIFICATION", v.Name + "  |  " + v.Category + "  |  Entrance fee: " + fee);

                if (txn.VisitorCount >= Transaction.MaxVisitors)
                {
                    Console.WriteLine("The maximum number of visitors for one transaction is reached.");
                    addMore = false;
                }
                else
                {
                    addMore = ConsoleHelper.YesNo("Add another visitor to this transaction?");
                    if (addMore)
                        ClearScreenAndScrollback();
                }
            }

            ClearScreenAndScrollback();
            ShowTransactionSummary(txn);

            txn.Payment = ProcessPayment(txn.TotalDue);
            if (txn.Payment == null)
            {
                Console.WriteLine("Transaction cancelled.");
                return;
            }

            _store.Complete(txn);
            _store.Save();
            LogAction("Complete " + txn.Type + " Transaction", txn.ReceiptNo + "; amount=" + txn.TotalDue.ToString("0.00") + "; payment=" + (txn.Payment == null ? "Unknown" : txn.Payment.GetType().Name));
          
            ClearScreenAndScrollback();
            ReceiptPrinter.Print(txn);
            ConsoleHelper.Pause();
        }

        private Visitor ReadVisitor()
        {
            Console.WriteLine();
            ConsoleHelper.Header("VISITOR INFORMATION");
            Console.WriteLine();
            Visitor v = new Visitor();
            v.Name = ConsoleHelper.ReadText("Visitor name: ");

            Console.WriteLine();
            Console.WriteLine("SEX");
            Console.WriteLine("  1. Male");
            Console.WriteLine("  2. Female");
            if (ConsoleHelper.ReadInt("Enter choice (1-2): ", 1, 2) == 1) v.Sex = "Male";
            else v.Sex = "Female";

            Console.WriteLine();
            Console.WriteLine("AGE");
            v.Age = ConsoleHelper.ReadInt("Enter age: ", 0, 120);

            Console.WriteLine();
            Console.WriteLine("ORIGIN");
            Console.WriteLine("  1. Local");
            Console.WriteLine("  2. Foreign");
            if (ConsoleHelper.ReadInt("Enter choice (1-2): ", 1, 2) == 1) v.Origin = "Local";
            else v.Origin = "Foreign";
            Console.WriteLine();
            Console.WriteLine("PLACE OF ORIGIN");
            v.Place = ConsoleHelper.ReadText("Enter place of origin: ");

            if (v.Age >= 3)
            {
                Console.WriteLine();
                Console.WriteLine("PWD STATUS");
                v.IsPwd = ConsoleHelper.YesNo("Is the visitor a PWD?");
            }

            if (v.NeedsId)
            {
                Console.WriteLine();
                Console.WriteLine("ID VERIFICATION");
                v.IdNumber = ConsoleHelper.ReadText("ID number (" + v.Category + " ID): ");
            }

            v.ApplyFee(_store.Rates);
            return v;
        }

        private Payment ProcessPayment(decimal due)
        {
            if (due == 0m)
            {
                Console.WriteLine("No payment needed (FREE).");
                return new CashPayment(0m, 0m);
            }

            ShowSection("PAYMENT METHOD", "Amount due: " + ConsoleHelper.Money(due));
            Console.WriteLine("  1. Cash");
            Console.WriteLine("  2. E-Wallet");
            Console.WriteLine("  0. Cancel transaction");
            int method = ConsoleHelper.ReadInt("Choose (0-2): ", 0, 2);

            if (method == 0)
                return null;

            Console.WriteLine();

            if (method == 1)
            {
                decimal tendered = ConsoleHelper.ReadDecimal("Cash tendered: ", 0m, 100000000m);
                while (tendered < due)
                {
                    ConsoleHelper.Error("Insufficient cash. The total due is " + ConsoleHelper.Money(due) + ".");
                    tendered = ConsoleHelper.ReadDecimal("Cash tendered: ", 0m, 100000000m);
                }
                return new CashPayment(due, tendered);
            }

            Console.WriteLine("  1. GCash");
            Console.WriteLine("  2. Maya");
            string wallet = "Maya";
            if (ConsoleHelper.ReadInt("E-wallet (1-2): ", 1, 2) == 1) wallet = "GCash";

            Console.WriteLine();
            string reference = ConsoleHelper.Prompt("Reference number: ");
            while (!EWalletPayment.IsValidReference(reference))
            {
                ConsoleHelper.Error("The reference number must not be empty and must have only letters and digits.");
                reference = ConsoleHelper.Prompt("Reference number: ");
            }
            return new EWalletPayment(wallet, due, reference);
        }


        private void Services()
        {
            ClearScreenAndScrollback();
            Transaction txn = new Transaction(DateTime.Now, _user.Username, _user.Role, "Services");
            txn.ProcessedBy = string.IsNullOrWhiteSpace(_user.FullName) ? _user.Username : _user.FullName;
            Console.WriteLine("\nDate/Time: " + txn.Date.ToString("yyyy-MM-dd HH:mm") + "\n");

            while (true)
            {
                ClearScreenAndScrollback();
                Console.WriteLine("Date/Time: " + txn.Date.ToString("yyyy-MM-dd HH:mm"));
                ShowSection("ADD SERVICES", "Select a service or proceed to payment.");
                Console.WriteLine("  1. Cottage (Small)  " + ConsoleHelper.Money(_store.Rates.SmallCottageRate) + " / whole day");
                Console.WriteLine("  2. Cottage (Big)    " + ConsoleHelper.Money(_store.Rates.BigCottageRate) + " / whole day");
                Console.WriteLine("  3. Kayak            " + ConsoleHelper.Money(_store.Rates.KayakRate) + " / hour");
                Console.WriteLine("  4. Life Jacket      " + ConsoleHelper.Money(_store.Rates.LifeJacketRate) + " / hour");
                Console.WriteLine("  5. Banana Boat      " + ConsoleHelper.Money(_store.Rates.BananaBoatRate) + " / person");
                for (int i = 5; i < Inventory.ItemCount; i++)
                    Console.WriteLine("  " + (i + 1) + ". " + Inventory.ItemName((ItemType)i) + "  " +
                        ConsoleHelper.Money(_store.EquipmentRates.TryGetValue(i, out decimal customRate) ? customRate : 0m) +
                        " / " + (_store.EquipmentRateBases.TryGetValue(i, out string customBasis) ? customBasis : "Per Use"));
                int doneChoice = Inventory.ItemCount + 1;
                Console.WriteLine("  " + doneChoice + ". Done - proceed to payment");
                Console.WriteLine("  0. Cancel transaction");
                Console.WriteLine();
                int choice = ConsoleHelper.ReadInt("Choose (0-" + doneChoice + "): ", 0, doneChoice);
                Console.WriteLine();

                if (choice == 0)
                {
                    Console.WriteLine("Transaction cancelled.");
                    return;
                }

                if (choice == doneChoice)
                {
                    if (txn.ServiceCount == 0)
                    {
                        ConsoleHelper.Error("Add at least one service first.");
                        continue;
                    }
                    break;
                }

                if (txn.ServiceCount >= Transaction.MaxServices)
                {
                    ConsoleHelper.Error("You cannot add more services to this transaction. Choose Done to pay.");
                    continue;
                }

                ClearScreenAndScrollback();
                ConsoleHelper.Header(choice == 1 ? "COTTAGE (SMALL)" : choice == 2 ? "COTTAGE (BIG)" : choice == 3 ? "KAYAK RENTAL" : choice == 4 ? "LIFE JACKET RENTAL" : choice == 5 ? "BANANA BOAT RENTAL" : Inventory.ItemName((ItemType)(choice - 1)).ToUpperInvariant());
                Service added = null;
                if (choice == 1) added = AddCottage(txn, ItemType.CottageSmall);
                else if (choice == 2) added = AddCottage(txn, ItemType.CottageBig);
                else if (choice == 3) added = AddKayak(txn);
                else if (choice == 4) added = AddLifeJacket(txn);
                else if (choice == 5) added = AddBananaBoat(txn);
                else added = AddCustomEquipment(txn, (ItemType)(choice - 1));

                if (added != null)
                {
                    added.ApplyDiscount(_store.Rates);
                    txn.AddService(added);

                    string discountText = "";
                    if (added.DiscountGiven > 0m)
                        discountText = "  (discount -" + ConsoleHelper.Money(added.DiscountGiven) + ")";
                    Console.WriteLine();
                    Console.WriteLine("  -> Added: " + added.Describe() + " = " + ConsoleHelper.Money(added.ComputePrice()) + discountText);
                }
                ConsoleHelper.Pause();
            }

            ClearScreenAndScrollback();
            ShowTransactionSummary(txn);

            txn.Payment = ProcessPayment(txn.TotalDue);
            if (txn.Payment == null)
            {
                Console.WriteLine("Transaction cancelled. No stock was used.");
                return;
            }

            _store.Complete(txn);
            _store.Save();
            LogAction("Complete " + txn.Type + " Transaction", txn.ReceiptNo + "; amount=" + txn.TotalDue.ToString("0.00") + "; payment=" + (txn.Payment == null ? "Unknown" : txn.Payment.GetType().Name));
            // Show the official receipt alone, without previous entry/payment prompts.
            ClearScreenAndScrollback();
            ReceiptPrinter.Print(txn);
            ConsoleHelper.Pause();
        }

        private int AvailableNow(Transaction txn, ItemType item)
        {
            int pending = 0;
            for (int i = 0; i < txn.ServiceCount; i++)
            {
                if (txn.Services[i].Item == item)
                    pending += txn.Services[i].StockUnits;
            }
            return _store.Inventory.Available(item) - pending;
        }

        private void AskEligibility(Service s, string who)
        {
            Console.WriteLine("  Is " + who + " a Senior Citizen or PWD?");
            Console.WriteLine("  1. No");
            Console.WriteLine("  2. Senior Citizen");
            Console.WriteLine("  3. PWD");
            int choice = ConsoleHelper.ReadInt("Choose (1-3): ", 1, 3);

            if (choice == 1)
            {
                s.Eligibility = "None";
            }
            else
            {
                s.IdNumber = ConsoleHelper.ReadText("ID number: ");
                if (choice == 2) s.Eligibility = "Senior";
                else s.Eligibility = "PWD";
            }
        }

        private Service AddCustomEquipment(Transaction txn, ItemType item)
        {
            int available = AvailableNow(txn, item);
            if (available <= 0) { ConsoleHelper.Error("No stock available."); return null; }
            int qty = ConsoleHelper.ReadInt("Quantity (1-" + available + "): ", 1, available);
            string basis = _store.EquipmentRateBases.TryGetValue((int)item, out string savedBasis) ? savedBasis : "Per Use";
            int units = basis == "Per Hour" ? ConsoleHelper.ReadInt("Hours (1-24): ", 1, 24) : 1;
            decimal rate = _store.EquipmentRates.TryGetValue((int)item, out decimal savedRate) ? savedRate : 0m;
            var service = new CustomRentalService(Inventory.ItemName(item), item, rate, qty, units, basis);
            service.RenterName = ConsoleHelper.ReadText("Renter name: ");
            AskEligibility(service, "the renter");
            return service;
        }

        private Service AddCottage(Transaction txn, ItemType item)
        {
            int avail = AvailableNow(txn, item);
            Console.WriteLine("Available " + Inventory.ItemName(item) + ": " + avail);
            if (avail <= 0)
            {
                ConsoleHelper.Error("Not enough stock. No cottage of this kind is available.");
                return null;
            }

            Console.WriteLine();
            int qty = ConsoleHelper.ReadInt("Number of cottages (1-" + avail + "): ", 1, avail);
            Cottage c = new Cottage(_store.Rates, item, qty);
            c.RenterName = ConsoleHelper.ReadText("Lessee name (person who rents and pays): ");

            Console.WriteLine();
            AskEligibility(c, "the lessee");
            return c;
        }

        private Service AddKayak(Transaction txn)
        {
            int avail = AvailableNow(txn, ItemType.Kayak);
            Console.WriteLine("Available kayaks: " + avail);
            if (avail <= 0)
            {
                ConsoleHelper.Error("Not enough stock. No kayak is available.");
                return null;
            }

            Console.WriteLine();
            int qty = ConsoleHelper.ReadInt("Number of kayaks (1-" + avail + "): ", 1, avail);
            int hours = ConsoleHelper.ReadInt("Hours (1-24): ", 1, 24);
            Kayak k = new Kayak(_store.Rates, qty, hours);
            k.RenterName = ConsoleHelper.ReadText("Renter name (person who pays): ");

            Console.WriteLine();
            AskEligibility(k, "the renter");
            return k;
        }

        private Service AddLifeJacket(Transaction txn)
        {
            int avail = AvailableNow(txn, ItemType.LifeJacket);
            Console.WriteLine("Available life jackets: " + avail);
            if (avail <= 0)
            {
                ConsoleHelper.Error("Not enough stock. No life jacket is available.");
                return null;
            }

            Console.WriteLine();
            int qty = ConsoleHelper.ReadInt("Number of life jackets (1-" + avail + "): ", 1, avail);
            int hours = ConsoleHelper.ReadInt("Hours (1-24): ", 1, 24);
            LifeJacket lj = new LifeJacket(_store.Rates, qty, hours);
            lj.RenterName = ConsoleHelper.ReadText("Renter name (person who pays, no deposit): ");

            Console.WriteLine();
            AskEligibility(lj, "the renter");
            return lj;
        }

        private Service AddBananaBoat(Transaction txn)
        {
            int avail = AvailableNow(txn, ItemType.BananaBoat);
            Console.WriteLine("Available banana boats: " + avail);
            if (avail <= 0)
            {
                ConsoleHelper.Error("Not enough stock. No banana boat is available.");
                return null;
            }

            Console.WriteLine();
            Console.WriteLine("--------------------------------------------------------------");
            Console.WriteLine(Texts.SafetyNotice);
            Console.WriteLine("--------------------------------------------------------------");
            if (!ConsoleHelper.YesNo("Have ALL riders read this notice and have none of these conditions?"))
            {
                ConsoleHelper.Error("The ride cannot continue.");
                return null;
            }

            BananaBoat boat = new BananaBoat(_store.Rates);
            Console.WriteLine();
            Console.WriteLine("A ride needs " + BananaBoat.MinRiders + " to " + BananaBoat.MaxRiders
                + " riders, age " + BananaBoat.MinAge + " and above.");

            while (boat.RiderCount < BananaBoat.MaxRiders)
            {
                if (boat.RiderCount >= BananaBoat.MinRiders)
                {
                    Console.WriteLine();
                    if (!ConsoleHelper.YesNo("Add another rider? (" + boat.RiderCount + " accepted so far)"))
                        break;
                }

                Console.WriteLine();
                Console.WriteLine("Rider " + (boat.RiderCount + 1) + " (type 0 to go back or CANCEL to cancel the ride)");
                string name = ConsoleHelper.ReadText("Rider full name: ");
                if (name == "0" || name.ToUpper() == "CANCEL")
                {
                    Console.WriteLine("Banana boat ride cancelled.");
                    return null;
                }

                int age = ConsoleHelper.ReadInt("Rider age (0. Back): ", 0, 120);
                if (age == 0) { Console.WriteLine("Banana boat ride cancelled."); return null; }
                if (age < BananaBoat.MinAge)
                {
                    ConsoleHelper.Error("Riders must be at least " + BananaBoat.MinAge + " years old. Rider rejected.");
                    continue;
                }

                Console.WriteLine("  Rider eligibility:");
                Console.WriteLine("  1. Regular");
                Console.WriteLine("  2. Senior Citizen");
                Console.WriteLine("  3. PWD");
                int eligibilityChoice = ConsoleHelper.ReadInt("Choose (1-3): ", 1, 3);
                string eligibility = eligibilityChoice == 2 ? "Senior" : eligibilityChoice == 3 ? "PWD" : "None";
                string idNumber = eligibilityChoice == 1 ? "" : ConsoleHelper.ReadText("Rider ID number: ");
                decimal discount = 0m;
                if (eligibilityChoice != 1)
                {
                    decimal riderRate = boat.UnitRate;
                    decimal vat = Math.Round(riderRate * 12m / 112m, 2);
                    discount = Math.Round((riderRate / 1.12m) * _store.Rates.DiscountPercent / 100m, 2) + vat;
                }
                boat.AddRider(new Rider(name, age, eligibility, idNumber, discount));
                Console.WriteLine("  -> Rider accepted (" + boat.RiderCount + " so far).");
            }

            if (!boat.HasValidGroupSize)
            {
                ConsoleHelper.Error("A ride needs " + BananaBoat.MinRiders + " to " + BananaBoat.MaxRiders + " riders. The ride is cancelled.");
                return null;
            }

            return boat;
        }

        private void InventoryMenu()
        {
            while (true)
            {
                ClearScreenAndScrollback();
                _store.Refresh();
                Console.WriteLine();
                ConsoleHelper.Header("INVENTORY");

                Console.WriteLine("  1. View Stocks");
                Console.WriteLine("  2. Log Returned Rentals");
                Console.WriteLine("  0. Back");
                Console.WriteLine();
                int choice = ConsoleHelper.ReadInt("Choose (0-2): ", 0, 2);

                if (choice == 0) return;
                if (choice == 1)
                {
                    ClearScreenAndScrollback();
                    ConsoleHelper.Header("VIEW STOCKS");
                    StockScreen.Show(_store);
                    ConsoleHelper.Pause();
                }
                else
                {
                    LogReturnedRentals();
                }
            }
        }

        private Rental FindOpenRental(int id, string receipt)
        {
            for (int i = 0; i < _store.RentalCount; i++)
            {
                Rental r = _store.Rentals[i];
                if (r.Id == id && r.Outstanding > 0
                    && (receipt == "" || r.ReceiptNo.ToUpper() == receipt.ToUpper()))
                    return r;
            }
            return null;
        }

        private void LogReturnedRentals()
        {
            ClearScreenAndScrollback();
            Console.WriteLine();
            ConsoleHelper.Header("LOG RETURNED RENTALS");

            string receipt = ConsoleHelper.Prompt("Receipt number to search (press Enter to list all): ");
            Console.WriteLine();

            if (StockScreen.PrintRentals(_store, receipt, true) == 0)
            {
                Console.WriteLine("No unreturned rentals found.");
                ConsoleHelper.Pause();
                return;
            }

            Console.WriteLine();
            Rental rental = null;
            while (rental == null)
            {
                int id = ConsoleHelper.ReadInt("Enter the rental ID to update (0 to go back): ", 0, 1000000);
                if (id == 0) return;
                rental = FindOpenRental(id, receipt);
                if (rental == null) ConsoleHelper.Error("That rental ID is not in the list.");
            }

            Console.WriteLine();
            int returned = ConsoleHelper.ReadInt("Quantity returned (0-" + rental.Outstanding + "): ", 0, rental.Outstanding);
            int damaged = 0;
            if (returned > 0)
            {
                damaged = ConsoleHelper.ReadInt("How many returned items are damaged (0-" + returned + "): ", 0, returned);
            }
            rental.LogReturn(returned, _user.Username);
            if (damaged > 0)
            {
                rental.DamagedQty += damaged;
                ItemType item = rental.Item;
                int newMaintenance = _store.Inventory.Maintenance(item) + damaged;
                if (!_store.Inventory.SetMaintenance(item, newMaintenance))
                    throw new InvalidOperationException("Could not move damaged items to maintenance.");
            }

            if (rental.Outstanding > 0 && !rental.IsCottage)
            {
                int lost = ConsoleHelper.ReadInt("Quantity LOST, will not come back (0-" + rental.Outstanding + "): ", 0, rental.Outstanding);
                if (lost > 0)
                {
                    rental.LogLost(lost, _user.Username);
                    _store.Inventory.RemoveLost(rental.Item, lost);
                }
            }

            Console.WriteLine();
            _store.Save();
            LogAction("Update Rental Return", "Receipt=" + rental.ReceiptNo + "; equipment=" + Inventory.ItemName(rental.Item) + "; returned=" + returned + "; damaged=" + damaged + "; total lost=" + rental.LostQty + "; outstanding=" + rental.Outstanding);
            Console.WriteLine("Damaged recorded: " + damaged);
            Console.WriteLine("Updated. Status of rental " + rental.Id + ": " + rental.Status
                + " (" + rental.Outstanding + " still out).");
            ConsoleHelper.Pause();
        }
    }
}
