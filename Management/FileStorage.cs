using System;
using System.Globalization;
using System.IO;
using System.Threading;

namespace PalitonBeach
{
    public class FileStorage
    {
        private string _folder;

        public FileStorage(string folder)
        {
            _folder = folder;
        }

        private string PathOf(string fileName)
        {
            return Path.Combine(_folder, fileName);
        }

        private static string ToText(decimal value)
        {
            return value.ToString(CultureInfo.InvariantCulture);
        }

        private static string ToText(DateTime value)
        {
            return value.ToString("yyyy-MM-dd HH:mm:ss", CultureInfo.InvariantCulture);
        }

        private static decimal ToDecimal(string text)
        {
            return decimal.Parse(text, CultureInfo.InvariantCulture);
        }

        private static DateTime ToDate(string text)
        {
            string[] formats =
            {
                "yyyy-MM-dd HH:mm:ss", "yyyy-MM-dd HH:mm", "yyyy-MM-ddTHH:mm:ss",
                "dd/MM/yyyy HH:mm:ss", "dd/MM/yyyy HH:mm", "d/M/yyyy H:mm:ss", "d/M/yyyy H:mm",
                "MM/dd/yyyy HH:mm:ss", "MM/dd/yyyy HH:mm", "M/d/yyyy H:mm:ss", "M/d/yyyy H:mm",
                "yyyy-MM-dd"
            };
            if (DateTime.TryParseExact(text.Trim(), formats, CultureInfo.InvariantCulture,
                DateTimeStyles.None, out DateTime date))
                return date;

            throw new FormatException("Unsupported CSV date: '" + text
                + "'. Use yyyy-MM-dd HH:mm:ss or dd/MM/yyyy HH:mm.");
        }

        private static StreamReader OpenCsvForRead(string path)
        {
            IOException lastError = null;
            for (int attempt = 0; attempt < 8; attempt++)
            {
                try
                {
                    return new StreamReader(new FileStream(path, FileMode.Open,
                        FileAccess.Read, FileShare.ReadWrite | FileShare.Delete));
                }
                catch (IOException ex)
                {
                    lastError = ex;
                    Thread.Sleep(200);
                }
            }
            throw new IOException("CSV is still locked. Save and close it in WPS, then retry. "
                + lastError?.Message, lastError);
        }

        private static int ParseInventoryNumber(string[] fields, int index, int row, string column)
        {
            if (index >= fields.Length || !int.TryParse(fields[index].Trim(), out int number))
                throw new InvalidDataException("inventory.csv row " + row + ", " + column
                    + ": expected a whole number, found '"
                    + (index < fields.Length ? fields[index].Trim() : "(missing)") + "'.");
            if (number < 0)
                throw new InvalidDataException("inventory.csv row " + row + ", " + column
                    + ": quantity cannot be negative.");
            return number;
        }

        public void Save(DataStore store)
        {
            Directory.CreateDirectory(_folder);
            SaveAccounts(store);
            SaveRates(store);
            SaveRentalDiscount(store);
            SaveInventory(store);
            SaveEquipmentRates(store);
            SaveRentals(store);
            SaveTransactions(store);
            SaveVisitors(store);
            SaveServices(store);
            RemoveMigratedLegacyFiles();
        }

        private void RemoveMigratedLegacyFiles()
        {
            foreach (string oldName in new[] { "rentals.csv", "services.csv", "payment_details.csv", "rates.csv", "equipment_rates.csv" })
                if (File.Exists(PathOf(oldName))) File.Delete(PathOf(oldName));
        }

        private void MigrateOldFileName(string oldName, string newName)
        {
            if (File.Exists(PathOf(oldName)) && !File.Exists(PathOf(newName)))
                File.Move(PathOf(oldName), PathOf(newName));
        }

        private System.Collections.Generic.Dictionary<string, string[]> ReadLegacyPaymentDetails()
        {
            var result = new System.Collections.Generic.Dictionary<string, string[]>(StringComparer.OrdinalIgnoreCase);
            if (!File.Exists(PathOf("payment_details.csv"))) return result;
            using (var reader = OpenCsvForRead(PathOf("payment_details.csv")))
            {
                reader.ReadLine();
                string line;
                while ((line = reader.ReadLine()) != null)
                {
                    if (string.IsNullOrWhiteSpace(line)) continue;
                    string[] f = ParseCsv(line);
                    if (f.Length >= 3) result[f[0]] = new[] { f[1], f[2] };
                }
            }
            return result;
        }
        private static ItemType ParseItem(string value)
        {
            string name = (value ?? "").Trim();
            for (int i = 0; i < Inventory.ItemCount; i++)
                if (Inventory.ItemName((ItemType)i).Equals(name, StringComparison.OrdinalIgnoreCase))
                    return (ItemType)i;
            if (int.TryParse(name, out int oldId) && oldId >= 0 && oldId < Inventory.ItemCount)
                return (ItemType)oldId;
            throw new InvalidDataException("Unknown equipment name: '" + name + "'. Check inventory.csv.");
        }

        private void RegisterEquipmentNames(DataStore store)
        {
            if (!File.Exists(PathOf("inventory.csv"))) return;
            using (var reader = OpenCsvForRead(PathOf("inventory.csv")))
            {
                reader.ReadLine();
                string line;
                while ((line = reader.ReadLine()) != null)
                {
                    if (string.IsNullOrWhiteSpace(line)) continue;
                    string[] f = ParseCsv(line);
                    if (f.Length == 0 || int.TryParse(f[0].Trim(), out int _)) continue;
                    bool found = false;
                    for (int i = 0; i < Inventory.ItemCount; i++)
                        if (Inventory.ItemName((ItemType)i).Equals(f[0].Trim(), StringComparison.OrdinalIgnoreCase))
                        { found = true; break; }
                    if (!found && !store.Inventory.AddEquipment(f[0].Trim(), 0))
                        throw new InvalidDataException("Invalid equipment name in inventory.csv: " + f[0]);
                }
            }
        }

        private void SaveAccounts(DataStore store)
        {
            using (StreamWriter writer = new StreamWriter(PathOf("accounts.csv")))
            {
                writer.WriteLine("Role,Username,Password");
                if (store.Accounts.HasAccounts)
                {
                    writer.WriteLine("Admin," + store.Accounts.Admin.Username + "," + store.Accounts.Admin.Password);
                    if (store.Accounts.Teller != null)
                        writer.WriteLine("Teller," + store.Accounts.Teller.Username + "," + store.Accounts.Teller.Password);
                }
            }
        }

        private void SaveRates(DataStore store)
        {
            Rates r = store.Rates;
            using (StreamWriter writer = new StreamWriter(PathOf("entrance_fee_rates.csv")))
            {
                writer.WriteLine("Category,EntranceFee");
                writer.WriteLine("Child," + ToText(r.ChildFee));
                writer.WriteLine("Adult," + ToText(r.AdultFee));
                writer.WriteLine("Senior," + ToText(r.SeniorFee));
                writer.WriteLine("PWD," + ToText(r.PwdFee));
            }
        }

        private void SaveRentalDiscount(DataStore store)
        {
            using (StreamWriter writer = new StreamWriter(PathOf("rental_discount.csv")))
            {
                writer.WriteLine("DiscountType,Percentage");
                writer.WriteLine("Senior/PWD," + ToText(store.Rates.DiscountPercent));
            }
        }

        private void SaveInventory(DataStore store)
        {
            using (StreamWriter writer = new StreamWriter(PathOf("inventory.csv")))
            {
                writer.WriteLine("Item,TotalIncludesLost,Maintenance,Lost,Rented,Available");
                for (int i = 0; i < Inventory.ItemCount; i++)
                    writer.WriteLine(Inventory.ItemName((ItemType)i) + "," + store.Inventory.Total((ItemType)i) + ","
                        + store.Inventory.Maintenance((ItemType)i) + "," + (i < 2 ? "N/A" : store.Inventory.Lost((ItemType)i).ToString()) + ","
                        + store.Inventory.Out((ItemType)i) + "," + store.Inventory.Available((ItemType)i));
            }
        }

        private void SaveEquipmentRates(DataStore store)
        {
            using (StreamWriter writer = new StreamWriter(PathOf("rental_rates.csv")))
            {
                writer.WriteLine("Item,Rate,RateBasis");
                for (int i = 0; i < Inventory.ItemCount; i++)
                {
                    ItemType item = (ItemType)i;
                    decimal rate = i < 5 ? store.Rates.GetServiceRate(item)
                        : (store.EquipmentRates.TryGetValue(i, out decimal customRate) ? customRate : 0m);
                    string basis = i switch
                    {
                        0 or 1 => "Per Day",
                        2 or 3 => "Per Hour",
                        4 => "Per Rider",
                        _ => store.EquipmentRateBases.TryGetValue(i, out string customBasis) ? customBasis : "Per Use"
                    };
                    writer.WriteLine(CsvField(Inventory.ItemName(item)) + "," + ToText(rate) + "," + CsvField(basis));
                }
            }
        }

        private void LoadEquipmentRates(DataStore store)
        {
            if (!File.Exists(PathOf("rental_rates.csv"))) return;
            using (StreamReader reader = OpenCsvForRead(PathOf("rental_rates.csv")))
            {
                reader.ReadLine(); string line;
                while ((line = reader.ReadLine()) != null)
                {
                    if (string.IsNullOrWhiteSpace(line)) continue;
                    string[] f = ParseCsv(line);
                    if (f.Length < 2) throw new InvalidDataException("rental_rates.csv: missing Item or Rate: " + line);
                    int id = (int)ParseItem(f[0]);
                    if (!decimal.TryParse(f[1].Trim(), NumberStyles.Number, CultureInfo.InvariantCulture, out decimal rate) || rate < 0)
                        throw new InvalidDataException("rental_rates.csv: invalid Rate: " + line);
                    if (id == 0) store.Rates.SmallCottageRate = rate;
                    else if (id == 1) store.Rates.BigCottageRate = rate;
                    else if (id == 2) store.Rates.KayakRate = rate;
                    else if (id == 3) store.Rates.LifeJacketRate = rate;
                    else if (id == 4) store.Rates.BananaBoatRate = rate;
                    else
                    {
                        store.EquipmentRates[id] = rate;
                        store.EquipmentRateBases[id] = f.Length > 2 ? f[2] : "Per Use";
                    }
                }
            }
        }

        private void SaveRentals(DataStore store)
        {
            using (StreamWriter writer = new StreamWriter(PathOf("rental_log.csv")))
            {
                writer.WriteLine("Id,ReceiptNo,Item,Quantity,RenterName,Date,ReturnedQty,LostQty,LastUpdate,UpdatedBy,DamagedQty,IsCancelled");
                for (int i = 0; i < store.RentalCount; i++)
                {
                    Rental r = store.Rentals[i];
                    writer.WriteLine(r.Id + "," + r.ReceiptNo + "," + CsvField(Inventory.ItemName(r.Item)) + "," + r.Quantity + ","
                        + r.RenterName + "," + ToText(r.Date) + "," + r.ReturnedQty + "," + r.LostQty + ","
                        + r.LastUpdate + "," + r.UpdatedBy + "," + r.DamagedQty + "," + r.IsCancelled);
                }
            }
        }

        public void SaveRentalRecords(DataStore store)
        {
            Directory.CreateDirectory(_folder);
            SaveRentals(store);
        }

        public void SaveTransactionRecords(DataStore store)
        {
            Directory.CreateDirectory(_folder);
            string path = PathOf("transactions.csv");
            string temp = path + ".tmp";
            try
            {
                WriteTransactions(store, temp);
                File.Move(temp, path, true);
                if (File.Exists(PathOf("payment_details.csv"))) File.Delete(PathOf("payment_details.csv"));
            }
            finally
            {
                if (File.Exists(temp)) File.Delete(temp);
            }
        }

        private static string CsvField(string value)
        {
            value = (value ?? "").Replace('\r', ' ').Replace('\n', ' ');
            return value.Contains(',') || value.Contains('"')
                ? "\"" + value.Replace("\"", "\"\"") + "\"" : value;
        }

        private static string[] ParseCsv(string line)
        {
            var fields = new System.Collections.Generic.List<string>();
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
                { fields.Add(field.ToString()); field.Clear(); }
                else field.Append(c);
            }
            if (quoted) throw new InvalidDataException("Unclosed quoted CSV field.");
            fields.Add(field.ToString());
            return fields.ToArray();
        }

        private static string CsvValue(string[] fields, System.Collections.Generic.Dictionary<string, int> columns,
            string column, string fallback = "")
        {
            return columns.TryGetValue(column, out int index) && index < fields.Length
                ? fields[index] : fallback;
        }

        private void SaveTransactions(DataStore store)
        {
            WriteTransactions(store, PathOf("transactions.csv"));
        }

        private void WriteTransactions(DataStore store, string path)
        {
            using (StreamWriter writer = new StreamWriter(path))
            {
                writer.WriteLine("ReceiptNo,Date,Username,Role,Type,PaymentMethod,AmountDue,CashTendered,Change,EWalletReference,VatExclusiveSales,VatIncluded,ProcessedBy,Status,VoidReason,VoidedBy,VoidedAt");
                for (int i = 0; i < store.TransactionCount; i++)
                {
                    Transaction t = store.Transactions[i];

                    string reference = t.Payment is EWalletPayment wallet ? wallet.Reference : "";
                    decimal tendered = t.Payment is CashPayment cash ? cash.Tendered : 0m;
                    decimal change = t.Payment is CashPayment cashPayment ? cashPayment.Change : 0m;

                    writer.WriteLine(t.ReceiptNo + "," + ToText(t.Date) + "," + CsvField(t.Username) + "," + CsvField(t.Role) + ","
                        + t.Type + "," + t.Payment.Method + "," + ToText(t.Payment.AmountDue) + "," + ToText(tendered) + "," + ToText(change) + ","
                        + CsvField(reference) + "," + ToText(t.VatExclusiveSales) + "," + ToText(t.VatAmount) + "," + CsvField(t.ProcessedBy ?? t.Username) + ","
                        + (t.IsVoided ? "Voided" : "Completed") + ","
                        + CsvField(t.VoidReason) + "," + CsvField(t.VoidedBy) + "," + t.VoidedAt);
                }
            }
        }

        private void SaveVisitors(DataStore store)
        {
            using (StreamWriter writer = new StreamWriter(PathOf("visitors.csv")))
            {
                writer.WriteLine("ReceiptNo,Name,Sex,Age,Origin,Place,IsSenior,IsPwd,IdNumber,FeeCharged");
                for (int i = 0; i < store.TransactionCount; i++)
                {
                    Transaction t = store.Transactions[i];
                    for (int j = 0; j < t.VisitorCount; j++)
                    {
                        Visitor v = t.Visitors[j];
                        writer.WriteLine(t.ReceiptNo + "," + CsvField(v.Name) + "," + CsvField(v.Sex) + "," + v.Age + ","
                            + CsvField(v.Origin) + "," + CsvField(v.Place) + "," + v.IsSenior + "," + v.IsPwd + "," + CsvField(v.IdNumber) + ","
                            + ToText(v.FeeCharged));
                    }
                }
            }
        }

        private void SaveServices(DataStore store)
        {
            using (StreamWriter writer = new StreamWriter(PathOf("rental_details.csv")))
            {
                writer.WriteLine("ReceiptNo,Item,Quantity,RenterName,Eligibility,IdNumber,UnitRate,DiscountGiven,Hours,Riders");
                for (int i = 0; i < store.TransactionCount; i++)
                {
                    Transaction t = store.Transactions[i];
                    for (int j = 0; j < t.ServiceCount; j++)
                    {
                        Service s = t.Services[j];

                        int hours = 0;
                        if (s is Kayak) hours = ((Kayak)s).Hours;
                        if (s is LifeJacket) hours = ((LifeJacket)s).Hours;
                        if (s is CustomRentalService) hours = ((CustomRentalService)s).Units;

                        string riders = "";
                        if (s is BananaBoat)
                        {
                            BananaBoat boat = (BananaBoat)s;
                            for (int k = 0; k < boat.RiderCount; k++)
                            {
                                if (k > 0) riders += ";";
                                Rider rider = boat.Riders[k];
                                riders += rider.Name + ":" + rider.Age + ":" + rider.Eligibility + ":" + rider.IdNumber + ":" + ToText(rider.DiscountGiven);
                            }
                        }

                        writer.WriteLine(t.ReceiptNo + "," + CsvField(Inventory.ItemName(s.Item)) + "," + s.Quantity + ","
                            + CsvField(s.RenterName) + "," + CsvField(s.Eligibility) + "," + CsvField(s.IdNumber) + ","
                            + ToText(s.UnitRate) + "," + ToText(s.DiscountGiven) + "," + hours + "," + CsvField(riders));
                    }
                }
            }
        }

        public bool Load(DataStore store)
        {
            MigrateOldFileName("rentals.csv", "rental_log.csv");
            MigrateOldFileName("services.csv", "rental_details.csv");
            MigrateOldFileName("rates.csv", "entrance_fee_rates.csv");
            MigrateOldFileName("equipment_rates.csv", "rental_rates.csv");
            if (!File.Exists(PathOf("accounts.csv")))
                return false;

            LoadRates(store);
            LoadRentalDiscount(store);
            LoadAccounts(store);
            Inventory.ResetNames();
            RegisterEquipmentNames(store);
            LoadRentals(store);
            LoadInventory(store);
            
            LoadEquipmentRates(store);
            for (int i = 0; i < Inventory.ItemCount; i++)
            {
                ItemType item = (ItemType)i;
                if (store.Inventory.Available(item) < 0)
                    throw new InvalidDataException("inventory.csv: " + Inventory.ItemName(item)
                        + " has less stock than its rented, maintenance, and lost quantities.");
            }
            LoadTransactions(store);
            return store.Accounts.HasAccounts;
        }

        private void LoadAccounts(DataStore store)
        {
            AdminAccount admin = null;
            TellerAccount teller = null;

            using (StreamReader reader = OpenCsvForRead(PathOf("accounts.csv")))
            {
                reader.ReadLine();   
                string line;
                while ((line = reader.ReadLine()) != null)
                {
                    if (line.Trim() == "") continue;
                    string[] f = ParseCsv(line);   
                    if (f[0] == "Admin")
                    {
                        admin = new AdminAccount(f[1], "temporary");
                        admin.Password = f[2];
                        admin.FullName = f.Length > 3 ? f[3] : f[1];    
                    }
                    else
                    {
                        teller = new TellerAccount(f[1], "temporary");
                        teller.Password = f[2];
                        teller.FullName = f.Length > 3 ? f[3] : f[1];     
                    }
                }
            }

            if (admin != null)
                store.Accounts.Register(admin, teller);
        }

        private void LoadRates(DataStore store)
        {
            if (!File.Exists(PathOf("entrance_fee_rates.csv"))) return;

            Rates r = store.Rates;
            using (StreamReader reader = OpenCsvForRead(PathOf("entrance_fee_rates.csv")))
            {
                reader.ReadLine();
                string line;
                while ((line = reader.ReadLine()) != null)
                {
                    if (string.IsNullOrWhiteSpace(line)) continue;
                    string[] f = ParseCsv(line);
                    if (f.Length < 2)
                        throw new InvalidDataException("entrance_fee_rates.csv: expected Category,EntranceFee: " + line);
                    if (!decimal.TryParse(f[1].Trim(), NumberStyles.Number,
                        CultureInfo.InvariantCulture, out decimal value) || value < 0)
                        throw new InvalidDataException("entrance_fee_rates.csv: invalid entrance fee: " + line);

                    string category = f[0].Trim();
                    if (category == "Child" || category == "ChildFee") r.ChildFee = value;
                    else if (category == "Adult" || category == "AdultFee") r.AdultFee = value;
                    else if (category == "Senior" || category == "SeniorFee") r.SeniorFee = value;
                    else if (category == "PWD" || category == "PwdFee") r.PwdFee = value;
                    else if (category == "SmallCottageRate") r.SmallCottageRate = value;
                    else if (category == "BigCottageRate") r.BigCottageRate = value;
                    else if (category == "KayakRate") r.KayakRate = value;
                    else if (category == "LifeJacketRate") r.LifeJacketRate = value;
                    else if (category == "BananaBoatRate") r.BananaBoatRate = value;
                    else if (category == "DiscountPercent")
                    {
                        if (value > 100)
                            throw new InvalidDataException("entrance_fee_rates.csv: legacy DiscountPercent must be 0-100.");
                        r.DiscountPercent = value;
                    }
                }
            }
        }

        private void LoadRentalDiscount(DataStore store)
        {
            if (!File.Exists(PathOf("rental_discount.csv"))) return;
            using (StreamReader reader = OpenCsvForRead(PathOf("rental_discount.csv")))
            {
                reader.ReadLine();
                string line;
                bool found = false;
                while ((line = reader.ReadLine()) != null)
                {
                    if (string.IsNullOrWhiteSpace(line)) continue;
                    string[] f = ParseCsv(line);
                    if (f.Length != 2 || f[0].Trim() != "Senior/PWD")
                        throw new InvalidDataException("rental_discount.csv: expected Senior/PWD,Percentage: " + line);
                    if (found || !decimal.TryParse(f[1].Trim(), NumberStyles.Number,
                        CultureInfo.InvariantCulture, out decimal percentage) || percentage < 0 || percentage > 100)
                        throw new InvalidDataException("rental_discount.csv: percentage must be between 0 and 100, with one Senior/PWD row.");
                    store.Rates.DiscountPercent = percentage;
                    found = true;
                }
                if (!found)
                    throw new InvalidDataException("rental_discount.csv: missing Senior/PWD discount row.");
            }
        }

        private void LoadInventory(DataStore store)
        {
            if (!File.Exists(PathOf("inventory.csv"))) return;

            using (StreamReader reader = OpenCsvForRead(PathOf("inventory.csv")))
            {
                string header = reader.ReadLine();
                bool legacyTotals = header != null && !header.Contains("TotalIncludesLost");
                string line;
                int row = 1;
                while ((line = reader.ReadLine()) != null)
                {
                    row++;
                    if (line.Trim() == "") continue;
                    string[] f = ParseCsv(line);
                    if (f.Length < 2) throw new InvalidDataException("inventory.csv row " + row + ": missing columns.");
                    ItemType item;
                    int oldId;
                    if (int.TryParse(f[0], out oldId))
                    {
                        if (oldId < 0 || oldId >= Inventory.ItemCount)
                            throw new InvalidDataException("Unknown inventory item: " + f[0]);
                        item = (ItemType)oldId;
                    }
                    else
                    {
                        int found = -1;
                        for (int j = 0; j < Inventory.ItemCount; j++)
                            if (Inventory.ItemName((ItemType)j).Equals(f[0].Trim(), StringComparison.OrdinalIgnoreCase))
                                found = j;
                        if (found < 0)
                        {
                            if (!store.Inventory.AddEquipment(f[0].Trim(), 0))
                                throw new InvalidDataException("Invalid inventory item: " + f[0]);
                            found = Inventory.ItemCount - 1;
                        }
                        item = (ItemType)found;
                    }
                    int total = ParseInventoryNumber(f, 1, row, "TotalIncludesLost");
                    int maintenance = f.Length >= 4 ? ParseInventoryNumber(f, 2, row, "Maintenance") : 0;
                    int lost = 0;
                    if (f.Length >= 4)
                    {
                        if ((int)item < 2)
                        {
                            string cottageLost = f[3].Trim();
                            if (!cottageLost.Equals("N/A", StringComparison.OrdinalIgnoreCase) && cottageLost != "0")
                                throw new InvalidDataException("inventory.csv row " + row
                                    + ": cottage Lost must be N/A (legacy 0 is accepted).");
                        }
                        else
                            lost = ParseInventoryNumber(f, 3, row, "Lost");
                    }
                    
                    if (legacyTotals) total += lost;
                    if (!store.Inventory.SetTotal(item, total))
                        throw new InvalidDataException("Invalid inventory total: " + line);
                    if (f.Length >= 4)
                        store.Inventory.LoadStatus(item, maintenance, lost);
                }
            }
        }

        private void LoadRentals(DataStore store)
        {
            if (!File.Exists(PathOf("rental_log.csv"))) return;

            using (StreamReader reader = OpenCsvForRead(PathOf("rental_log.csv")))
            {
                reader.ReadLine();
                string line;
                while ((line = reader.ReadLine()) != null)
                {
                    if (line.Trim() == "") continue;
                    string[] f = ParseCsv(line);

                    Rental r = new Rental(int.Parse(f[0]), f[1], ParseItem(f[2]), int.Parse(f[3]),
                        f[4], ToDate(f[5]));
                    r.ReturnedQty = int.Parse(f[6]);
                    r.LostQty = int.Parse(f[7]);
                    r.LastUpdate = f[8];
                    r.UpdatedBy = f[9];
                    r.DamagedQty = f.Length > 10 && f[10].Trim() != "" ? int.Parse(f[10]) : 0;
                    r.IsCancelled = f.Length > 11 && bool.TryParse(f[11].Trim(), out bool cancelled) && cancelled;
                    if (r.DamagedQty < 0 || r.DamagedQty > r.ReturnedQty)
                        throw new System.IO.InvalidDataException("Invalid damaged quantity for rental " + r.Id);
                    store.AddRental(r);
                }
            }
        }

        private void LoadTransactions(DataStore store)
        {
            
            if (!File.Exists(PathOf("transactions.csv"))) return;

            var legacyPayments = ReadLegacyPaymentDetails();
            using (StreamReader reader = OpenCsvForRead(PathOf("transactions.csv")))
            {
                string header = reader.ReadLine();
                if (header == null) return;
                string[] names = ParseCsv(header);
                var columns = new System.Collections.Generic.Dictionary<string, int>(StringComparer.OrdinalIgnoreCase);
                for (int i = 0; i < names.Length; i++) columns[names[i].Trim().TrimStart('\ufeff')] = i;
                string[] required = { "ReceiptNo", "Date", "Username", "Role", "Type",
                    "PaymentMethod", "EWalletReference" };
                if (!columns.ContainsKey("Total") && !columns.ContainsKey("AmountDue"))
                    throw new InvalidDataException("transactions.csv is missing required column: AmountDue");
                foreach (string name in required)
                    if (!columns.ContainsKey(name))
                        throw new InvalidDataException("transactions.csv is missing required column: " + name);

                string line;
                int row = 1;
                while ((line = reader.ReadLine()) != null)
                {
                    row++;
                    if (line.Trim() == "") continue;
                    string[] f = ParseCsv(line);
                    string Field(string key, string fallback = "") => CsvValue(f, columns, key, fallback);
                    try
                    {
                        Transaction t = new Transaction(ToDate(Field("Date")), Field("Username"),
                            Field("Role"), Field("Type"));
                        t.ReceiptNo = Field("ReceiptNo");
                        t.ProcessedBy = Field("ProcessedBy", t.Username);
                        t.IsVoided = Field("Status", "Completed").Equals("Voided", StringComparison.OrdinalIgnoreCase);
                        t.VoidReason = Field("VoidReason");
                        t.VoidedBy = Field("VoidedBy");
                        t.VoidedAt = Field("VoidedAt");
                        decimal due = ToDecimal(columns.ContainsKey("Total") ? Field("Total") : Field("AmountDue"));
                        string method = Field("PaymentMethod");
                        if (method == "Cash")
                        {
                            string tendered = Field("CashTendered",
                                legacyPayments.TryGetValue(t.ReceiptNo, out string[] oldCash) ? oldCash[0] : ToText(due));
                            t.Payment = new CashPayment(due, ToDecimal(tendered));
                        }
                        else
                        {
                            string reference = Field("EWalletReference");
                            if (string.IsNullOrEmpty(reference) && legacyPayments.TryGetValue(t.ReceiptNo, out string[] oldWallet))
                                reference = oldWallet[1];
                            t.Payment = new EWalletPayment(method, due, reference);
                        }
                        store.AddTransaction(t);
                    }
                    catch (Exception ex) when (ex is FormatException || ex is IndexOutOfRangeException || ex is ArgumentException)
                    {
                        throw new InvalidDataException("transactions.csv row " + row + ": " + ex.Message, ex);
                    }
                }
            }

            if (File.Exists(PathOf("visitors.csv")))
            {
                using (StreamReader reader = OpenCsvForRead(PathOf("visitors.csv")))
                {
                    reader.ReadLine();
                    string line;
                    while ((line = reader.ReadLine()) != null)
                    {
                        if (line.Trim() == "") continue;
                        string[] f = ParseCsv(line);

                        Visitor v = new Visitor();
                        v.Name = f[1];
                        v.Sex = f[2];
                        v.Age = int.Parse(f[3]);
                        v.Origin = f[4];
                        v.Place = f[5];
                        bool hasSeniorColumn = f.Length >= 10;
                        v.IsSenior = hasSeniorColumn ? bool.Parse(f[6]) : v.Age >= 60;
                        v.IsPwd = bool.Parse(f[hasSeniorColumn ? 7 : 6]);
                        v.IdNumber = f[hasSeniorColumn ? 8 : 7];
                        v.FeeCharged = ToDecimal(f[hasSeniorColumn ? 9 : 8]);

                        store.FindTransaction(f[0]).AddVisitor(v);
                    }
                }
            }

            if (File.Exists(PathOf("rental_details.csv")))
            {
                using (StreamReader reader = OpenCsvForRead(PathOf("rental_details.csv")))
                {
                    reader.ReadLine();
                    string line;
                    while ((line = reader.ReadLine()) != null)
                    {
                        if (line.Trim() == "") continue;
                        string[] f = ParseCsv(line);

                        ItemType item = ParseItem(f[1]);
                        int quantity = int.Parse(f[2]);
                        int hours = int.Parse(f[8]);

                        Service s;
                        if ((int)item >= 5)
                        {
                            s = new CustomRentalService(Inventory.ItemName(item), item, ToDecimal(f[6]), quantity, hours,
                                store.EquipmentRateBases.TryGetValue((int)item, out string basis) ? basis : "Per Use");
                        }
                        else if (item == ItemType.CottageSmall || item == ItemType.CottageBig)
                        {
                            s = new Cottage(store.Rates, item, quantity);
                        }
                        else if (item == ItemType.Kayak)
                        {
                            s = new Kayak(store.Rates, quantity, hours);
                        }
                        else if (item == ItemType.LifeJacket)
                        {
                            s = new LifeJacket(store.Rates, quantity, hours);
                        }
                        else
                        {
                            BananaBoat boat = new BananaBoat(store.Rates);
                            if (f[9] != "")
                            {
                                string[] riders = f[9].Split(';');
                                for (int r = 0; r < riders.Length; r++)
                                {
                                    string[] parts = riders[r].Split(':');
                                    if (parts.Length >= 5)
                                        boat.AddRider(new Rider(parts[0], int.Parse(parts[1]), parts[2], parts[3], ToDecimal(parts[4])));
                                    else
                                        boat.AddRider(new Rider(parts[0], int.Parse(parts[1])));
                                }
                            }
                            s = boat;
                        }

                        s.RenterName = f[3];
                        s.Eligibility = f[4];
                        s.IdNumber = f[5];
                        s.UnitRate = ToDecimal(f[6]);
                        s.DiscountGiven = ToDecimal(f[7]);

                        store.FindTransaction(f[0]).AddService(s);
                    }
                }
            }
        }
    }
}
