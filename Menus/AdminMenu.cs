using System;
using Spectre.Console;

namespace PalitonBeach
{
    public class AdminMenu
    {
        private DataStore _store;
        private Account _user;

        public AdminMenu(DataStore store, Account user)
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
                string path = System.IO.Path.Combine(folder, "admin_activity_log.csv");
                bool newFile = !System.IO.File.Exists(path) || new System.IO.FileInfo(path).Length == 0;
                using (var writer = new System.IO.StreamWriter(path, true, System.Text.Encoding.UTF8))
                {
                    if (newFile) writer.WriteLine("DateTime,AdminName,Action,Details");
                    writer.WriteLine(Csv(DateTime.Now.ToString("yyyy-MM-dd HH:mm:ss")) + "," +
                        Csv(string.IsNullOrWhiteSpace(_user.FullName) ? _user.Username : _user.FullName) + "," + Csv(action) + "," + Csv(details));
                }
                Console.WriteLine("Updated by: " + (string.IsNullOrWhiteSpace(_user.FullName) ? _user.Username : _user.FullName).ToUpperInvariant());
            }
            catch (Exception ex)
            {
                ConsoleHelper.Error("Action saved, but admin activity log failed: " + ex.Message);
            }
        }

        private static string Csv(string value)
        {
            return "\"" + (value ?? "").Replace("\"", "\"\"").Replace("\r", " ").Replace("\n", " ") + "\"";
        }

        public void Run()
        {
            while (true)
            {
                _store.Refresh();
                ClearScreenAndScrollback();
                ConsoleHelper.Header("ADMIN MENU");

                Console.WriteLine("  1. View Records");
                Console.WriteLine("  2. Manage Inventory");
                Console.WriteLine("  3. Manage Rental Services");
                Console.WriteLine("  4. Generate Reports");
                Console.WriteLine("  5. Manage Rates and Discounts");
                Console.WriteLine("  6. Manage Admin Account");
                Console.WriteLine("  7. Manage Teller Account");
                Console.WriteLine("  8. View Activity Logs");
                Console.WriteLine("  9. Logout");
                Console.WriteLine();
                int choice = ConsoleHelper.ReadInt("Choose (1-9): ", 1, 9);

                if (choice == 1)
                {
                    ViewRecords();
                }

                else if (choice == 2)
                {
                    ManageStock();
                }

                else if (choice == 3) ManageRentalServices();
                else if (choice == 4) GenerateReports();
                else if (choice == 5) ManageRates();
                else if (choice == 6) ManageAdminAccount();
                else if (choice == 7) ManageTellerAccount();
                else if (choice == 8) ActivityLogsMenu();
                else return;

            }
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

        private void ActivityLogsMenu()
        {
            while (true)
            {
                ClearScreenAndScrollback();
                ConsoleHelper.Header("VIEW ACTIVITY LOGS");
                Console.WriteLine("  1. Admin Activity Log");
                Console.WriteLine("  2. Teller Activity Log");
                Console.WriteLine("  0. Back");
                Console.WriteLine();
                int choice = ConsoleHelper.ReadInt("Choose (0-2): ", 0, 2);
                if (choice == 0) return;
                ViewActivityLog(choice == 1);
            }
        }

        private void ViewActivityLog(bool admin)
        {
            ClearScreenAndScrollback();
            ConsoleHelper.Header(admin ? "ADMIN ACTIVITY LOG" : "TELLER ACTIVITY LOG");
            string path = System.IO.Path.Combine(AppDomain.CurrentDomain.BaseDirectory,
                "data", admin ? "admin_activity_log.csv" : "teller_activity_log.csv");
            if (!System.IO.File.Exists(path))
            {
                Console.WriteLine("  No " + (admin ? "admin" : "teller") + " activity has been recorded yet.");
                ConsoleHelper.Pause();
                return;
            }
            try
            {
                var table = new Table().Border(TableBorder.Square);
                table.AddColumn("Date & Time");
                table.AddColumn(admin ? "Admin" : "Teller");
                table.AddColumn("Action");
                table.AddColumn("Details");
                int count = 0;
                using (var reader = new System.IO.StreamReader(new System.IO.FileStream(path,
                    System.IO.FileMode.Open, System.IO.FileAccess.Read, System.IO.FileShare.ReadWrite)))
                {
                    reader.ReadLine(); 
                    string line;
                    while ((line = reader.ReadLine()) != null)
                    {
                        if (string.IsNullOrWhiteSpace(line)) continue;
                        var fields = ParseActivityCsv(line);
                        if (fields.Count != 4) continue;
                        table.AddRow(EscapeTable(fields[0]), EscapeTable(fields[1]),
                            EscapeTable(fields[2]), EscapeTable(fields[3]));
                        count++;
                    }
                }
                if (count == 0) Console.WriteLine("  No " + (admin ? "admin" : "teller") + " activity has been recorded yet.");
                else AnsiConsole.Write(table);
            }
            catch (Exception ex)
            {
                ConsoleHelper.Error("Unable to read activity log: " + ex.Message);
            }
            ConsoleHelper.Pause();
        }

        private static string EscapeTable(string value)
        {
            return Markup.Escape(value ?? "");
        }

        private static System.Collections.Generic.List<string> ParseActivityCsv(string line)
        {
            var result = new System.Collections.Generic.List<string>();
            var field = new System.Text.StringBuilder();
            bool quoted = false;
            for (int i = 0; i < line.Length; i++)
            {
                char c = line[i];
                if (c == '"')
                {
                    if (quoted && i + 1 < line.Length && line[i + 1] == '"')
                    { field.Append('"'); i++; }
                    else quoted = !quoted;
                }
                else if (c == ',' && !quoted)
                { result.Add(field.ToString()); field.Clear(); }
                else field.Append(c);
            }
            result.Add(field.ToString());
            return result;
        }

        private void ViewRecords()
        {
            while (true)
            {
                ClearScreenAndScrollback();
                _store.Refresh();
                Console.WriteLine();
                ConsoleHelper.Header("VIEW RECORDS");

                Console.WriteLine("  1. Saved transactions");
                Console.WriteLine("  2. Rental log");
                Console.WriteLine("  3. Visitor Records");
                Console.WriteLine("  4. Reprint a receipt");
                Console.WriteLine("  5. Void Transaction");
                Console.WriteLine("  0. Back");
                Console.WriteLine();
                int choice = ConsoleHelper.ReadInt("Choose (0-5): ", 0, 5);
                if (choice == 0)
                {
                    return;
                }

                ClearScreenAndScrollback();
                ConsoleHelper.Header(choice == 1 ? "SAVED TRANSACTIONS" : choice == 2 ? "RENTAL LOG" : choice == 3 ? "VISITOR RECORDS" : choice == 4 ? "REPRINT RECEIPT" : "VOID TRANSACTION");

                if (choice == 1)
                {
                    SavedTransactionsMenu();
                }
                else if (choice == 2)
                {
                    RentalLogMenu();
                }
                else if (choice == 3)
                {
                    VisitorRecordsMenu();
                }
                else if (choice == 5)
                {
                    VoidTransactionScreen();
                }
                else
                {
                    string receipt = ConsoleHelper.Prompt("Receipt number (e.g. PB-000001): ");
                    Transaction t = _store.FindTransaction(receipt);
                    if (t == null)
                    {
                        ConsoleHelper.Error("Receipt not found.");
                    }
                    else
                    {
                        ReceiptPrinter.Print(t);
                    }

                    ConsoleHelper.Pause();
                }
            }
        }


        private void RentalLogMenu()
        {
            while (true)
            {
                ClearScreenAndScrollback();
                _store.Refresh();
                ConsoleHelper.Header("RENTAL LOG");
                Console.WriteLine("  1. View All Rentals");
                Console.WriteLine("  2. Search by Receipt Number");
                Console.WriteLine("  3. Search by Date");
                Console.WriteLine("  4. Search by Month");
                Console.WriteLine("  5. Search by Renter Name");
                Console.WriteLine("  6. Search by Teller Name");
                Console.WriteLine("  0. Back");
                Console.WriteLine();
                int choice = ConsoleHelper.ReadInt("Choose (0-6): ", 0, 6);
                if (choice == 0) return;

                ClearScreenAndScrollback();
                ConsoleHelper.Header(choice == 1 ? "ALL RENTALS" :
                    choice == 2 ? "SEARCH BY RECEIPT NUMBER" :
                    choice == 3 ? "SEARCH BY DATE" : choice == 4 ? "SEARCH BY MONTH" :
                    choice == 5 ? "SEARCH BY RENTER NAME" : "SEARCH BY TELLER NAME");

                string receipt = "";
                string renterName = "";
                string tellerName = "";
                DateTime? date = null;
                int year = 0;
                int month = 0;
                if (choice == 2)
                {
                    receipt = ConsoleHelper.Prompt("Receipt number (0 to go back): ").Trim();
                    if (receipt == "0") continue;
                }
                else if (choice == 3)
                {
                    while (true)
                    {
                        string input = ConsoleHelper.Prompt("Enter date (DD/MM/YYYY, 0 to go back): ").Trim();
                        if (input == "0") break;
                        if (DateTime.TryParseExact(input, "dd/MM/yyyy",
                            System.Globalization.CultureInfo.InvariantCulture,
                            System.Globalization.DateTimeStyles.None, out DateTime parsed))
                        {
                            date = parsed;
                            break;
                        }
                        ConsoleHelper.Error("Invalid date. Use DD/MM/YYYY.");
                    }
                    if (!date.HasValue) continue;
                }
                else if (choice == 4)
                {
                    year = ConsoleHelper.ReadInt("Enter Year (YYYY): ", 1, 9999);
                    month = ConsoleHelper.ReadInt("Enter Month (1-12): ", 1, 12);
                }

                else if (choice == 5 || choice == 6)
                {
                    string name = ConsoleHelper.Prompt(choice == 5 ? "Renter name (0 to go back): " : "Teller name (0 to go back): ").Trim();
                    if (name == "0") continue;
                    if (name.Length == 0) { ConsoleHelper.Error("Search cannot be blank."); ConsoleHelper.Pause(); continue; }
                    if (choice == 5) renterName = name; else tellerName = name;
                }

                Console.WriteLine();
                if (StockScreen.PrintRentals(_store, receipt, false, date, year, month, renterName, tellerName) == 0)
                    Console.WriteLine("No matching rentals found.");
                ConsoleHelper.Pause();
            }
        }

        private void SavedTransactionsMenu()
        {
            while (true)
            {
                ClearScreenAndScrollback();
                _store.Refresh();
                ConsoleHelper.Header("SAVED TRANSACTIONS");
                Console.WriteLine("  1. View All Transactions");
                Console.WriteLine("  2. Search by Receipt Number");
                Console.WriteLine("  3. Search by Date");
                Console.WriteLine("  4. Search by Month");
                Console.WriteLine("  5. Search by Teller Name");
                Console.WriteLine("  0. Back");
                Console.WriteLine();
                int choice = ConsoleHelper.ReadInt("Choose (0-5): ", 0, 5);
                if (choice == 0) return;

                ClearScreenAndScrollback();
                ConsoleHelper.Header(choice == 1 ? "ALL TRANSACTIONS" :
                    choice == 2 ? "SEARCH BY RECEIPT NUMBER" :
                    choice == 3 ? "SEARCH BY DATE" : choice == 4 ? "SEARCH BY MONTH" : "SEARCH BY TELLER NAME");

                string receipt = "";
                string tellerName = "";
                DateTime date = DateTime.MinValue;
                int year = 0;
                int month = 0;
                if (choice == 2)
                {
                    receipt = ConsoleHelper.Prompt("Receipt number (0 to go back): ").Trim();
                    if (receipt == "0") continue;
                }
                else if (choice == 3)
                {
                    while (true)
                    {
                        string input = ConsoleHelper.Prompt("Enter date (DD/MM/YYYY, 0 to go back): ").Trim();
                        if (input == "0") break;
                        if (DateTime.TryParseExact(input, "dd/MM/yyyy",
                            System.Globalization.CultureInfo.InvariantCulture,
                            System.Globalization.DateTimeStyles.None, out date)) break;
                        ConsoleHelper.Error("Invalid date. Use DD/MM/YYYY.");
                    }
                    if (date == DateTime.MinValue) continue;
                }
                else if (choice == 4)
                {
                    year = ConsoleHelper.ReadInt("Enter Year (YYYY): ", 1, 9999);
                    month = ConsoleHelper.ReadInt("Enter Month (1-12): ", 1, 12);
                }

                else if (choice == 5)
                {
                    tellerName = ConsoleHelper.Prompt("Teller name (0 to go back): ").Trim();
                    if (tellerName == "0") continue;
                    if (tellerName.Length == 0) { ConsoleHelper.Error("Search cannot be blank."); ConsoleHelper.Pause(); continue; }
                }

                Console.WriteLine();
                var table = new Table().Border(TableBorder.Square);
                table.Title("TRANSACTION RECORDS");
                foreach (string header in new[] { "Receipt", "Date & Time", "Type", "Payment", "Total", "Processed By", "Status" })
                    table.AddColumn(header);
                int matches = 0;
                for (int i = 0; i < _store.TransactionCount; i++)
                {
                    Transaction t = _store.Transactions[i];
                    if (choice == 2 && !t.ReceiptNo.Equals(receipt, StringComparison.OrdinalIgnoreCase)) continue;
                    if (choice == 3 && t.Date.Date != date.Date) continue;
                    if (choice == 4 && (t.Date.Year != year || t.Date.Month != month)) continue;
                    if (choice == 5 && (t.ProcessedBy ?? "").IndexOf(tellerName, StringComparison.OrdinalIgnoreCase) < 0) continue;
                    matches++;
                    table.AddRow(
                        Markup.Escape(t.ReceiptNo ?? ""),
                        t.Date.ToString("dd/MM/yyyy HH:mm"),
                        Markup.Escape(t.Type ?? ""),
                        Markup.Escape(t.Payment?.Method ?? ""),
                        Markup.Escape(ConsoleHelper.Money(t.TotalDue)),
                        Markup.Escape(string.IsNullOrWhiteSpace(t.ProcessedBy) ? t.Username ?? "" : t.ProcessedBy),
                        t.IsVoided ? "Voided" : "Completed");
                }
                if (matches == 0) Console.WriteLine("No matching transactions found.");
                else AnsiConsole.Write(table);
                ConsoleHelper.Pause();
            }
        }

        private void VisitorRecordsMenu()
        {
            while (true)
            {
                ClearScreenAndScrollback();
                _store.Refresh();
                ConsoleHelper.Header("VISITOR RECORDS");
                Console.WriteLine("  1. View All Visitors");
                Console.WriteLine("  2. Search by Receipt Number");
                Console.WriteLine("  3. Search by Visitor Name");
                Console.WriteLine("  4. Search by Date");
                Console.WriteLine("  5. Search by Month");
                Console.WriteLine("  6. Search by Teller Name");
                Console.WriteLine("  0. Back");
                Console.WriteLine();
                int choice = ConsoleHelper.ReadInt("Choose (0-6): ", 0, 6);
                if (choice == 0) return;

                ClearScreenAndScrollback();
                ConsoleHelper.Header(choice == 1 ? "ALL VISITORS" :
                    choice == 2 ? "SEARCH BY RECEIPT NUMBER" :
                    choice == 3 ? "SEARCH BY VISITOR NAME" :
                    choice == 4 ? "SEARCH BY DATE" : choice == 5 ? "SEARCH BY MONTH" : "SEARCH BY TELLER NAME");
                string query = "";
                DateTime? date = null;
                int year = 0, month = 0;
                if (choice == 2 || choice == 3 || choice == 6)
                {
                    query = ConsoleHelper.Prompt(choice == 2 ? "Receipt number (0 to go back): " : choice == 3 ? "Visitor name (0 to go back): " : "Teller name (0 to go back): ").Trim();
                    if (query == "0") continue;
                    if (query.Length == 0) { ConsoleHelper.Error("Search cannot be blank."); ConsoleHelper.Pause(); continue; }
                }
                else if (choice == 4)
                {
                    while (true)
                    {
                        string input = ConsoleHelper.Prompt("Enter date (DD/MM/YYYY, 0 to go back): ").Trim();
                        if (input == "0") break;
                        if (DateTime.TryParseExact(input, "dd/MM/yyyy", System.Globalization.CultureInfo.InvariantCulture,
                            System.Globalization.DateTimeStyles.None, out DateTime parsed)) { date = parsed; break; }
                        ConsoleHelper.Error("Invalid date. Use DD/MM/YYYY.");
                    }
                    if (!date.HasValue) continue;
                }
                else if (choice == 5)
                {
                    year = ConsoleHelper.ReadInt("Enter Year (YYYY): ", 1, 9999);
                    month = ConsoleHelper.ReadInt("Enter Month (1-12): ", 1, 12);
                }
                Console.WriteLine();
                var table = new Table().Border(TableBorder.Square);
                table.Title("VISITOR RECORDS");
                foreach (string header in new[] { "Receipt", "Name", "Age", "Sex", "Category", "Origin", "Place", "Date & Time" })
                    table.AddColumn(header);
                int matches = 0;
                for (int i = 0; i < _store.TransactionCount; i++)
                {
                    Transaction t = _store.Transactions[i];
                    if (choice == 2 && !string.Equals(t.ReceiptNo, query, StringComparison.OrdinalIgnoreCase)) continue;
                    if (choice == 4 && t.Date.Date != date.Value.Date) continue;
                    if (choice == 5 && (t.Date.Year != year || t.Date.Month != month)) continue;
                    if (choice == 6 && (t.ProcessedBy ?? "").IndexOf(query, StringComparison.OrdinalIgnoreCase) < 0) continue;
                    for (int j = 0; j < t.VisitorCount; j++)
                    {
                        Visitor v = t.Visitors[j];
                        if (v == null) continue;
                        if (choice == 3 && (v.Name == null || v.Name.IndexOf(query, StringComparison.OrdinalIgnoreCase) < 0)) continue;
                        matches++;
                        table.AddRow(Markup.Escape(t.ReceiptNo ?? ""), Markup.Escape(v.Name ?? ""),
                            v.Age.ToString(), Markup.Escape(v.Sex ?? ""), Markup.Escape(v.Category ?? ""),
                            Markup.Escape(v.Origin ?? ""), Markup.Escape(v.Place ?? ""), t.Date.ToString("dd/MM/yyyy HH:mm"));
                    }
                }
                if (matches == 0) Console.WriteLine("No matching visitors found.");
                else AnsiConsole.Write(table);
                ConsoleHelper.Pause();
            }
        }

        private void VoidTransactionScreen()
        {
            Console.WriteLine();
            string receipt = ConsoleHelper.Prompt("Receipt number (0 to go back): ");
            if (receipt == "0") return;
            Transaction t = _store.FindTransaction(receipt);
            if (t == null)
            {
                ConsoleHelper.Error("Receipt not found.");
                ConsoleHelper.Pause();
                return;
            }
            Console.WriteLine();
            Console.WriteLine("Receipt No. : " + t.ReceiptNo);
            Console.WriteLine("Date        : " + t.Date.ToString("yyyy-MM-dd HH:mm"));
            Console.WriteLine("Total       : " + ConsoleHelper.Money(t.TotalDue));
            Console.WriteLine("Status      : " + (t.IsVoided ? "Voided" : "Completed"));
            Console.WriteLine();
            if (t.IsVoided)
            {
                ConsoleHelper.Error("This transaction has already been voided.");
                ConsoleHelper.Pause();
                return;
            }
            bool hasRentals = false;
            bool blocked = false;
            for (int i = 0; i < _store.RentalCount; i++)
            {
                Rental r = _store.Rentals[i];
                if (!r.ReceiptNo.Equals(t.ReceiptNo, StringComparison.OrdinalIgnoreCase)) continue;
                hasRentals = true;
                Console.WriteLine("Rental: " + Inventory.ItemName(r.Item) + " | Qty: " + r.Quantity
                    + " | Returned: " + r.ReturnedQty + " | Still out: " + r.Outstanding
                    + " | Damaged: " + r.DamagedQty + " | Lost: " + r.LostQty);
                if (r.IsCancelled || r.DamagedQty > 0 || r.LostQty > 0) blocked = true;
            }
            if (blocked)
            {
                ConsoleHelper.Error("Cannot void: this receipt has cancelled, damaged, or lost rental items. Admin review is required.");
                ConsoleHelper.Pause();
                return;
            }
            if (hasRentals)
            {
                Console.WriteLine();
                Console.WriteLine("Verify ALL rented items for this receipt before continuing.");
                Console.WriteLine();
                bool itemsPresent = ConsoleHelper.YesNo("Are all rented items physically present and accounted for? (Y/N): ");
                bool itemsUndamaged = false;
                if (itemsPresent)
                {
                    Console.WriteLine();
                    itemsUndamaged = ConsoleHelper.YesNo("Are all items complete and undamaged? (Y/N): ");
                }
                if (!itemsPresent || !itemsUndamaged)
                {
                    Console.WriteLine();
                    Console.WriteLine("Void blocked. Ensure all items are present and undamaged first.");
                    ConsoleHelper.Pause();
                    return;
                }
            }
            Console.WriteLine();
            string reason = ConsoleHelper.ReadText("Reason for voiding: ");
            Console.WriteLine();
            if (!ConsoleHelper.YesNo("Are you sure you want to void this transaction? (Y/N): "))
            {
                Console.WriteLine();
                Console.WriteLine("Void cancelled. No changes saved.");
                ConsoleHelper.Pause();
                return;
            }
            if (_store.VoidTransaction(t, reason, _user.Username, hasRentals))
            {
                Console.WriteLine();
                Console.WriteLine("Transaction successfully voided.");
                LogAction("Void Transaction", t.ReceiptNo + " - " + reason);
            }
            Console.WriteLine();
            ConsoleHelper.Pause();
        }

        private void ManageStock()
        {
            while (true)
            {
                ClearScreenAndScrollback();
                _store.Refresh();
                Console.WriteLine();
                ConsoleHelper.Header("MANAGE INVENTORY");
                Console.WriteLine("1. View Inventory");
                Console.WriteLine("2. Update Total Stock");
                Console.WriteLine("3. Manage Item Status");
                Console.WriteLine("0. Back");
                int choice = ConsoleHelper.ReadInt("Choose (0-3): ", 0, 3);
                if (choice == 0) return;
                if (choice == 1)
                {
                    ClearScreenAndScrollback();
                    ConsoleHelper.Header("VIEW INVENTORY");
                    StockScreen.Show(_store);
                    ConsoleHelper.Pause();
                }
                else if (choice == 2)
                {
                    ClearScreenAndScrollback();
                    ConsoleHelper.Header("UPDATE TOTAL STOCK");
                    ItemType? selected = SelectInventoryItem();
                    if (!selected.HasValue) continue;
                    ItemType item = selected.Value;
                    int? newStock = ReadRentalIntOrBack("New total stock (0. Back): ", 0, 100000);
                    if (!newStock.HasValue) continue;
                    int qty = newStock.Value;
                    if (_store.Inventory.SetTotal(item, qty))
                    {
                        _store.Save();
                        Console.WriteLine("Total stock updated.");
                        LogAction("Update Total Stock", Inventory.ItemName(item) + ": total=" + qty);
                    }
                    else ConsoleHelper.Error("Total cannot be below rented, maintenance and lost quantities.");
                    ConsoleHelper.Pause();
                }
                else if (choice == 3) ManageItemStatus();

            }
        }

        private void ManageRentalServices()
        {
            while (true)
            {
                ClearScreenAndScrollback();
                if (!_store.Refresh()) { ConsoleHelper.Pause(); return; }
                ConsoleHelper.Header("MANAGE RENTAL SERVICES");
                Console.WriteLine("  1. View Rental Services");
                Console.WriteLine("  2. Add Rental Service");
                Console.WriteLine("  3. Rename Rental Service");
                Console.WriteLine("  4. Delete Rental Service");
                Console.WriteLine("  5. Update Rental Rate");
                Console.WriteLine("  0. Back");
                Console.WriteLine();
                int choice = ConsoleHelper.ReadInt("Choose (0-5): ", 0, 5);
                if (choice == 0) return;
                if (choice == 1)
                {
                    ClearScreenAndScrollback();
                    ConsoleHelper.Header("RENTAL SERVICES AND INVENTORY");
                    
                    var services = new Table().Border(TableBorder.Rounded);
                    services.AddColumn("No.");
                    services.AddColumn("Equipment");
                    services.AddColumn(new TableColumn("Total").RightAligned());
                    services.AddColumn(new TableColumn("Available").RightAligned());
                    services.AddColumn(new TableColumn("Rental Rate").RightAligned());
                    for (int i = 0; i < Inventory.ItemCount; i++)
                    {
                        var item = (ItemType)i;
                        decimal rate = i < 5
                            ? _store.Rates.GetServiceRate(item)
                            : (_store.EquipmentRates.TryGetValue(i, out decimal customRate) ? customRate : 0m);
                        string displayedRate = i >= 5 && !_store.EquipmentRates.ContainsKey(i)
                            ? "Not set"
                            : ConsoleHelper.Money(rate);
                        string rateBasis = i switch
                        {
                            0 or 1 => "Day",
                            2 or 3 => "Hour",
                            4 => "Rider",
                            _ => _store.EquipmentRateBases.TryGetValue(i, out string? savedBasis)
                                ? savedBasis.Replace("Per ", "").Replace("Whole ", "")
                                : ""
                        };
                        if (displayedRate != "Not set" && !string.IsNullOrWhiteSpace(rateBasis))
                            displayedRate += " / " + rateBasis;
                        services.AddRow((i + 1).ToString(),
                            Markup.Escape(Inventory.ItemName(item)),
                            _store.Inventory.Total(item).ToString(),
                            _store.Inventory.Available(item).ToString(),
                            Markup.Escape(displayedRate));
                    }
                    AnsiConsole.Write(services);
                    ConsoleHelper.Pause();
                }
                else if (choice == 2)
                {
                    ClearScreenAndScrollback();
                    ConsoleHelper.Header("ADD RENTAL SERVICE");
                    Console.WriteLine("Enter 0 at any prompt to return without saving.\n");
                    string? name = ReadRentalTextOrBack("Rental equipment name (0. Back): ");
                    if (name == null) continue;
                    int? total = ReadRentalIntOrBack("Total stock (0. Back): ", 0, 100000);
                    if (!total.HasValue) continue;
                    decimal? rate = ReadRentalDecimalOrBack("Rental rate in PHP (0. Back): ", 0m, 1000000m);
                    if (!rate.HasValue) continue;
                    string? basis = ChooseRateBasisOrBack();
                    if (basis == null) continue;
                    if (_store.Inventory.AddEquipment(name, total.Value))
                    {
                        int id = Inventory.ItemCount - 1;
                        _store.EquipmentRates[id] = rate.Value;
                        _store.EquipmentRateBases[id] = basis;
                        _store.Save();
                        LogAction("Add Rental Service", name);
                        Console.WriteLine("Rental service and inventory entry added. Teller can now rent it.");
                    }
                    else ConsoleHelper.Error("Invalid or duplicate equipment name.");
                    ConsoleHelper.Pause();
                }
                else if (choice == 3)
                {
                    ClearScreenAndScrollback();
                    ConsoleHelper.Header("RENAME RENTAL SERVICE");
                    ItemType? selected = SelectInventoryItem();
                    if (!selected.HasValue) continue;
                    string? name = ReadRentalTextOrBack("New equipment name (0. Back): ");
                    if (name == null) continue;
                    if (_store.Inventory.RenameEquipment(selected.Value, name))
                    { _store.Save(); LogAction("Rename Rental Service", name); }
                    else ConsoleHelper.Error("Only newly added equipment can be renamed. Name must be unique.");
                    ConsoleHelper.Pause();
                }
                else if (choice == 4)
                {
                    ClearScreenAndScrollback();
                    ConsoleHelper.Header("DELETE RENTAL SERVICE");
                    ItemType? selected = SelectInventoryItem();
                    if (!selected.HasValue) continue;
                    int id = (int)selected.Value;
                    bool history = false;
                    for (int i = 0; i < _store.RentalCount; i++)
                        if ((int)_store.Rentals[i].Item == id) history = true;
                    if (history || id < 5 || id != Inventory.ItemCount - 1)
                        ConsoleHelper.Error("For record safety, only the newest custom item with no rental history can be deleted.");
                    else if (ConsoleHelper.YesNo("Permanently delete this equipment?"))
                    {
                        if (_store.Inventory.DeleteLastEquipment(selected.Value))
                        { _store.EquipmentRates.Remove(id); _store.EquipmentRateBases.Remove(id); _store.Save(); LogAction("Delete Rental Service", "Item " + id); }
                        else ConsoleHelper.Error("Cannot delete equipment with outstanding, maintenance or lost units.");
                    }
                    ConsoleHelper.Pause();
                }
                else if (choice == 5)
                {
                    ClearScreenAndScrollback();
                    ConsoleHelper.Header("UPDATE RENTAL RATE");
                    ItemType? selected = SelectInventoryItem();
                    if (!selected.HasValue) continue;
                    int id = (int)selected.Value;
                    if (id < 5) ConsoleHelper.Error("Built-in rental rates are managed in Manage Rates and Discounts.");
                    else
                    {
                        decimal? newRate = ReadRentalDecimalOrBack("New rate (0. Back): ", 0m, 1000000m);
                        if (!newRate.HasValue) continue;
                        string? newBasis = ChooseRateBasisOrBack();
                        if (newBasis == null) continue;
                        _store.EquipmentRates[id] = newRate.Value;
                        _store.EquipmentRateBases[id] = newBasis;
                        _store.Save(); LogAction("Update Equipment Rate", Inventory.ItemName(selected.Value));
                    }
                    ConsoleHelper.Pause();
                }
            }
        }

        private static string? ReadUsernameOrBack(string label, Account other)
        {
            while (true)
            {
                string name = ConsoleHelper.Prompt(label);
                if (name == "0") return null;
                string? error = AccountManager.ValidateUsername(name, other);
                if (error == null) return name;
                ConsoleHelper.Error(error);
            }
        }

        private static string? ReadPasswordOrBack(string label, Account other)
        {
            while (true)
            {
                string password = ConsoleHelper.Prompt(label);
                if (password == "0") return null;
                string? error = AccountManager.ValidatePassword(password, other);
                if (error != null) { ConsoleHelper.Error(error); continue; }
                string confirmation = ConsoleHelper.Prompt("Confirm password (0. Back): ");
                if (confirmation == "0") return null;
                if (password == confirmation) return password;
                ConsoleHelper.Error("Passwords do not match.");
            }
        }

        private static string? ReadRentalTextOrBack(string prompt)
        {
            while (true)
            {
                string value = ConsoleHelper.Prompt(prompt);
                if (value == "0") return null;
                value = value.Replace(",", " ").Replace(";", " ").Replace(":", " ").Trim();
                if (value.Length > 0) return value;
                ConsoleHelper.Error("Equipment name cannot be empty. Enter 0 to go back.");
            }
        }

        private static int? ReadRentalIntOrBack(string prompt, int min, int max)
        {
            while (true)
            {
                string value = ConsoleHelper.Prompt(prompt);
                if (value == "0") return null;
                if (int.TryParse(value, out int number) && number >= min && number <= max)
                    return number;
                ConsoleHelper.Error("Enter a valid quantity, or 0 to go back.");
            }
        }

        private static decimal? ReadRentalDecimalOrBack(string prompt, decimal min, decimal max)
        {
            while (true)
            {
                string value = ConsoleHelper.Prompt(prompt);
                if (value == "0") return null;
                if (decimal.TryParse(value, out decimal number) && number >= min && number <= max)
                    return number;
                ConsoleHelper.Error("Enter a valid rate, or 0 to go back.");
            }
        }

        private static string? ChooseRateBasisOrBack()
        {
            string[] bases = { "Per Hour", "Whole Day", "Per Session", "Per Ride", "Fixed Rate" };
            Console.WriteLine("\nRate basis options:");
            for (int i = 0; i < bases.Length; i++)
                Console.WriteLine("  " + (i + 1) + ". " + bases[i]);
            Console.WriteLine("  0. Back");
            while (true)
            {
                string value = ConsoleHelper.Prompt("Choose rate basis (0-5): ");
                if (value == "0") return null;
                if (int.TryParse(value, out int choice) && choice >= 1 && choice <= bases.Length)
                    return bases[choice - 1];
                ConsoleHelper.Error("Choose 0 through 5.");
            }
        }

        private static string ChooseRateBasis()
        {
            string[] bases = { "Per Hour", "Whole Day", "Per Session", "Per Use", "Fixed Rate" };
            Console.WriteLine();
            Console.WriteLine("Rate basis options:");
            for (int i = 0; i < bases.Length; i++)
                Console.WriteLine("  " + (i + 1) + ". " + bases[i]);
            Console.WriteLine();
            int selection = ConsoleHelper.ReadInt("Rate basis (1-5): ", 1, 5);
            return bases[selection - 1];
        }

        private ItemType? SelectInventoryItem()
        {
            Console.WriteLine();
            StockScreen.ShowTable(_store);
            Console.WriteLine();
            for (int i = 0; i < Inventory.ItemCount; i++)
                Console.WriteLine("  " + (i + 1) + ". " + Inventory.ItemName((ItemType)i));
            Console.WriteLine("  0. Back");
            Console.WriteLine();
            int choice = ConsoleHelper.ReadInt("Select item (0-" + Inventory.ItemCount + "): ", 0, Inventory.ItemCount);
            if (choice == 0) return null;
            return (ItemType)(choice - 1);
        }

        private void ManageItemStatus()
        {
            while (true)
            {
                ClearScreenAndScrollback();
                _store.Refresh();
                Console.WriteLine();
                ConsoleHelper.Header("MANAGE ITEM STATUS");
                Console.WriteLine("1. Maintenance");
                Console.WriteLine("2. Lost Items");
                Console.WriteLine("0. Back");
                int choice = ConsoleHelper.ReadInt("Choose (0-2): ", 0, 2);
                if (choice == 0) return;
                if (choice == 1) ManageMaintenance();
                else ManageLostItems();
            }
        }

        private void ManageMaintenance()
        {
            while (true)
            {
                ClearScreenAndScrollback();
                _store.Refresh();
                Console.WriteLine();
                ConsoleHelper.Header("MAINTENANCE");
                Console.WriteLine("1. Mark as Under Maintenance");
                Console.WriteLine("2. Mark as Available");
                Console.WriteLine("0. Back");
                int choice = ConsoleHelper.ReadInt("Choose (0-2): ", 0, 2);
                if (choice == 0) return;
                ClearScreenAndScrollback();
                ConsoleHelper.Header(choice == 1 ? "MARK AS UNDER MAINTENANCE" : "MARK AS AVAILABLE");
                ItemType? selected = SelectInventoryItem();
                if (!selected.HasValue) continue;
                ItemType item = selected.Value;
                int maximum = choice == 1 ? _store.Inventory.Available(item) : _store.Inventory.Maintenance(item);
                if (maximum == 0)
                {
                    ConsoleHelper.Error("No eligible items for this action.");
                    ConsoleHelper.Pause();
                    continue;
                }
                int? requestedQuantity = ReadRentalIntOrBack("Quantity (1-" + maximum + ", 0. Back): ", 1, maximum);
                if (!requestedQuantity.HasValue) continue;
                int quantity = requestedQuantity.Value;
                int newMaintenance = _store.Inventory.Maintenance(item) + (choice == 1 ? quantity : -quantity);
                if (_store.Inventory.SetMaintenance(item, newMaintenance))
                {
                    _store.Save();
                    Console.WriteLine(choice == 1 ? "Item marked as under maintenance." : "Item marked as available.");
                    LogAction(choice == 1 ? "Under Maintenance" : "Mark Available", Inventory.ItemName(item) + ": quantity=" + quantity);
                }
                ConsoleHelper.Pause();
            }
        }

        private ItemType? SelectLostItem()
        {
            Console.WriteLine();
            StockScreen.ShowTable(_store, true);
            Console.WriteLine();
            Console.WriteLine("1. Kayak");
            Console.WriteLine("2. Life Jacket");
            Console.WriteLine("3. Banana Boat");
            Console.WriteLine("0. Back");
            int choice = ConsoleHelper.ReadInt("Select item (0-3): ", 0, 3);
            if (choice == 0) return null;
            return (ItemType)(choice + 1);
        }

        private void ManageLostItems()
        {
            while (true)
            {
                ClearScreenAndScrollback();
                _store.Refresh();
                Console.WriteLine();
                ConsoleHelper.Header("LOST ITEMS");
                Console.WriteLine("1. Report Lost Item");
                Console.WriteLine("2. Mark as Recovered");
                Console.WriteLine("0. Back");
                int choice = ConsoleHelper.ReadInt("Choose (0-2): ", 0, 2);
                if (choice == 0) return;
                ClearScreenAndScrollback();
                ConsoleHelper.Header(choice == 1 ? "REPORT LOST ITEM" : "MARK AS RECOVERED");
                ItemType? selected = SelectLostItem();
                if (!selected.HasValue) continue;
                ItemType item = selected.Value;
                Console.WriteLine();
                Console.WriteLine("Selected item: " + Inventory.ItemName(item));
                int maximum = choice == 1 ? _store.Inventory.Available(item) : _store.Inventory.Lost(item);
                if (maximum == 0)
                {
                    ConsoleHelper.Error("No eligible items for this action.");
                    ConsoleHelper.Pause();
                    continue;
                }
                int? requestedQuantity = ReadRentalIntOrBack("Quantity (1-" + maximum + ", 0. Back): ", 1, maximum);
                if (!requestedQuantity.HasValue) continue;
                int quantity = requestedQuantity.Value;
                Console.WriteLine();
                if (choice == 1)
                {
                    if (_store.Inventory.ReportLost(item, quantity))
                    {
                        _store.Save();
                        Console.WriteLine("Lost item recorded.");
                        LogAction("Report Lost Item", Inventory.ItemName(item) + ": quantity=" + quantity);
                    }
                }
                else
                {
                    ConsoleHelper.Header("CONDITION OF RECOVERED ITEM");
                    Console.WriteLine("1. Good Condition (Available)");
                    Console.WriteLine("2. Needs Maintenance");
                    Console.WriteLine();
                    int condition = ConsoleHelper.ReadInt("Enter choice (0-2, 0. Back): ", 0, 2);
                    if (condition == 0) continue;
                    if (_store.Inventory.RecoverLost(item, quantity, condition == 2))
                    {
                        _store.Save();
                        Console.WriteLine();
                        Console.WriteLine("Item recovered successfully.");
                        LogAction("Recover Lost Item", Inventory.ItemName(item) + ": quantity=" + quantity + "; status=" + (condition == 1 ? "Available" : "Maintenance"));
                        Console.WriteLine("Item: " + Inventory.ItemName(item));
                        Console.WriteLine("Quantity recovered: " + quantity);
                        Console.WriteLine("New status: " + (condition == 1 ? "Available" : "Under Maintenance"));
                        Console.WriteLine();
                        StockScreen.ShowTable(_store);
                    }
                }
                ConsoleHelper.Pause();
            }
        }


        private void GenerateReports()
        {
            ClearScreenAndScrollback();
            Console.WriteLine();
            ConsoleHelper.Header("GENERATE REPORTS");

            Console.WriteLine("  1. Monthly Report");
            Console.WriteLine("  2. Annual Report");
            Console.WriteLine("  0. Back");
            Console.WriteLine();
            int choice = ConsoleHelper.ReadInt("Choose (0-2): ", 0, 2);
            if (choice == 0) 
            { 
                return; 
            }

            Console.WriteLine();
            Report report;    
            if (choice == 1)
            {
                int month = ConsoleHelper.ReadInt("Month (1-12): ", 1, 12);
                int year = ConsoleHelper.ReadInt("Year (e.g. 2026): ", 2000, 2100);
                report = new MonthlyReport(_store, year, month);
            }
            else
            {
                int year = ConsoleHelper.ReadInt("Year (e.g. 2026): ", 2000, 2100);
                report = new AnnualReport(_store, year);
            }

            Console.WriteLine();

            ClearScreenAndScrollback();
            ConsoleHelper.Header(report.Title);

            if (report is MonthlyReport monthly) monthly.Display();
            else if (report is AnnualReport annual) annual.Display();
            else Console.WriteLine(report.Build());
            ConsoleHelper.Pause();
        }

        

        private decimal ReadRate()
        {
            return ConsoleHelper.ReadDecimal("New rate: ", 0.01m, 1000000m);
        }

        private void ManageRates()
        {
            while (true)
            {
                ClearScreenAndScrollback();
                _store.Refresh();
                Rates r = _store.Rates;
                Console.WriteLine();
                ConsoleHelper.Header("MANAGE RATES AND DISCOUNTS");

                Console.WriteLine("  1. Entrance fee - Child          " + ConsoleHelper.Money(r.ChildFee));
                Console.WriteLine("  2. Entrance fee - Regular/Adult  " + ConsoleHelper.Money(r.AdultFee));
                Console.WriteLine("  3. Entrance fee - Senior         " + ConsoleHelper.Money(r.SeniorFee));
                Console.WriteLine("  4. Entrance fee - PWD            " + ConsoleHelper.Money(r.PwdFee));
                Console.WriteLine("  5. Cottage (Small) per day       " + ConsoleHelper.Money(r.SmallCottageRate));
                Console.WriteLine("  6. Cottage (Big) per day         " + ConsoleHelper.Money(r.BigCottageRate));
                Console.WriteLine("  7. Kayak per hour                " + ConsoleHelper.Money(r.KayakRate));
                Console.WriteLine("  8. Life jacket per hour          " + ConsoleHelper.Money(r.LifeJacketRate));
                Console.WriteLine("  9. Banana boat per person        " + ConsoleHelper.Money(r.BananaBoatRate));
                Console.WriteLine(" 10. Senior/PWD rental discount    " + r.DiscountPercent.ToString("0.##") + "%");
                Console.WriteLine("  0. Back   (Infant entrance is always FREE)");
                Console.WriteLine();
                int choice = ConsoleHelper.ReadInt("Choose (0-10): ", 0, 10);
                if (choice == 0) 
                { 
                    return; 
                }

                string rateName = choice switch
                {
                    1 => "Child entrance fee", 2 => "Adult entrance fee", 3 => "Senior entrance fee",
                    4 => "PWD entrance fee", 5 => "Small cottage", 6 => "Big cottage",
                    7 => "Kayak", 8 => "Life jacket", 9 => "Banana boat", _ => "Senior/PWD discount"
                };
                decimal oldValue = choice switch
                {
                    1 => r.ChildFee, 2 => r.AdultFee, 3 => r.SeniorFee, 4 => r.PwdFee,
                    5 => r.SmallCottageRate, 6 => r.BigCottageRate, 7 => r.KayakRate,
                    8 => r.LifeJacketRate, 9 => r.BananaBoatRate, _ => r.DiscountPercent
                };
                ClearScreenAndScrollback();
                ConsoleHelper.Header("UPDATE " + rateName.ToUpperInvariant());
                Console.WriteLine("Current value: " + (choice == 10 ? oldValue.ToString("0.##") + "%" : ConsoleHelper.Money(oldValue)));
                Console.WriteLine();
                if (choice == 1)
                {
                    r.ChildFee = ReadRate();
                }

                else if (choice == 2)
                {
                    r.AdultFee = ReadRate();
                }

                else if (choice == 3)
                {
                    r.SeniorFee = ReadRate();
                }

                else if (choice == 4)
                {
                    r.PwdFee = ReadRate();
                }

                else if (choice == 5)
                {
                    r.SmallCottageRate = ReadRate();
                }

                else if (choice == 6)
                {
                    r.BigCottageRate = ReadRate();
                }

                else if (choice == 7)
                {
                    r.KayakRate = ReadRate();
                }

                else if (choice == 8)
                {
                    r.LifeJacketRate = ReadRate();
                }

                else if (choice == 9)
                {
                    r.BananaBoatRate = ReadRate();
                }

                else
                {
                    r.DiscountPercent = ConsoleHelper.ReadDecimal("New discount percentage (0-100): ", 0m, 100m);
                }

                Console.WriteLine();
                _store.Save();
                decimal newValue = choice switch
                {
                    1 => r.ChildFee, 2 => r.AdultFee, 3 => r.SeniorFee, 4 => r.PwdFee,
                    5 => r.SmallCottageRate, 6 => r.BigCottageRate, 7 => r.KayakRate,
                    8 => r.LifeJacketRate, 9 => r.BananaBoatRate, _ => r.DiscountPercent
                };
                Console.WriteLine("Saved. Past transactions keep the rates they were charged.");
                LogAction("Update Rate", rateName + ": " + oldValue + " -> " + newValue);
                ConsoleHelper.Pause();
            }
        }


        private void ManageAdminAccount()
        {
            while (true)
            {
                ClearScreenAndScrollback();
                ConsoleHelper.Header("MANAGE ADMIN ACCOUNT");
                Console.WriteLine("1. View Admin Account");
                Console.WriteLine("2. Update Admin Username");
                Console.WriteLine("3. Change Admin Password");
                Console.WriteLine("0. Back");
                Console.WriteLine();
                int choice = ConsoleHelper.ReadInt("Choose (0-3): ", 0, 3);
                if (choice == 0) return;

                ClearScreenAndScrollback();
                ConsoleHelper.Header(choice == 1 ? "VIEW ADMIN ACCOUNT" : choice == 2 ? "UPDATE ADMIN USERNAME" : "CHANGE ADMIN PASSWORD");
                Account admin = _store.Accounts.Admin;
                Account teller = _store.Accounts.Teller;
                Console.WriteLine();
                if (choice == 1)
                {
                    Console.WriteLine("Username  : " + admin.Username);
                    Console.WriteLine("Role      : " + admin.Role);
                }
                else if (choice == 2)
                {
                    string? username = ReadUsernameOrBack("New Admin username (0. Back): ", teller);
                    if (username == null) continue;
                    admin.Username = username;
                    _store.Save();
                    Console.WriteLine();
                    Console.WriteLine("Admin username updated successfully.");
                    LogAction("Update Admin Account", "Username changed");
                }
                else
                {
                    string current = ConsoleHelper.Prompt("Current Admin password (0. Back): ");
                    if (current == "0") continue;
                    if (!admin.CheckPassword(current))
                    {
                        ConsoleHelper.Error("Wrong password.");
                        ConsoleHelper.Pause();
                        continue;
                    }
                    string? password = ReadPasswordOrBack("New Admin password (0. Back): ", teller);
                    if (password == null) continue;
                    admin.SetPassword(password);
                    _store.Save();
                    Console.WriteLine();
                    Console.WriteLine("Admin password updated successfully.");
                    LogAction("Update Admin Account", "Password changed");
                }
                Console.WriteLine();
                ConsoleHelper.Pause();
            }
        }

        private void ManageTellerAccount()
        {
            while (true)
            {
                ClearScreenAndScrollback();
                ConsoleHelper.Header("MANAGE TELLER ACCOUNT");
                Console.WriteLine("1. View Teller Account");
                Console.WriteLine("2. Update Teller Username");
                Console.WriteLine("3. Change Teller Password");
                Console.WriteLine("0. Back");
                Console.WriteLine();
                int choice = ConsoleHelper.ReadInt("Choose (0-3): ", 0, 3);
                if (choice == 0) return;

                ClearScreenAndScrollback();
                ConsoleHelper.Header(choice == 1 ? "VIEW TELLER ACCOUNT" : choice == 2 ? "UPDATE TELLER USERNAME" : "CHANGE TELLER PASSWORD");
                Console.WriteLine();
                Account teller = _store.Accounts.Teller;
                Account admin = _store.Accounts.Admin;
                if (teller == null)
                {
                    ConsoleHelper.Error("No Teller account is registered.");
                    ConsoleHelper.Pause();
                    continue;
                }
                if (choice == 1)
                {
                    Console.WriteLine("Username  : " + teller.Username);
                    Console.WriteLine("Role      : " + teller.Role);
                }
                else if (choice == 2)
                {
                    string? username = ReadUsernameOrBack("New Teller username (0. Back): ", admin);
                    if (username == null) continue;
                    teller.Username = username;
                    _store.Save();
                    Console.WriteLine();
                    Console.WriteLine("Teller username updated successfully.");
                    LogAction("Update Teller Account", "Username changed");
                }
                else
                {
                    string? password = ReadPasswordOrBack("New Teller password (0. Back): ", admin);
                    if (password == null) continue;
                    teller.SetPassword(password);
                    _store.Save();
                    Console.WriteLine();
                    Console.WriteLine("Teller password updated successfully.");
                    LogAction("Update Teller Account", "Password changed");
                }
                Console.WriteLine();
                ConsoleHelper.Pause();
            }
        }

        private static string ReadAccountName()
        {
            while (true)
            {
                string name = ConsoleHelper.Prompt("Full name: ").Trim();
                if (name.Length >= 2 && !name.Contains(",")) return name;
                ConsoleHelper.Error("Enter a full name (at least 2 characters, no commas).");
            }
        }

    }
}
