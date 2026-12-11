using System;

namespace PalitonBeach
{
    public class DataStore
    {
        private FileStorage _storage;

        public DataStore(FileStorage storage)
        {
            _storage = storage;
            Rates = new Rates();
            Accounts = new AccountManager();
            Transactions = new Transaction[2000];
            Rentals = new Rental[5000];
            Inventory = new Inventory(Rentals);
        }

        public System.Collections.Generic.Dictionary<int, decimal> EquipmentRates { get; private set; } = new System.Collections.Generic.Dictionary<int, decimal>();
        public System.Collections.Generic.Dictionary<int, string> EquipmentRateBases { get; private set; } = new System.Collections.Generic.Dictionary<int, string>();
        public Rates Rates 
        { 
            get; 
            private set; 
        }
        public Inventory Inventory 
        { 
            get; 
            private set; 
        }
        public AccountManager Accounts 
        { 
            get; 
            private set; 
        }

        public Transaction[] Transactions 
        { 
            get; 
            private set; 
        }
        public int TransactionCount 
        { 
            get; 
            private set; 
        }

        public Rental[] Rentals 
        { 
            get; 
            private set; 
        }
        public int RentalCount 
        { 
            get; 
            private set; 
        }

        public bool HasRoom
        {
            get
            {
                return TransactionCount < Transactions.Length
                    && RentalCount + Transaction.MaxServices <= Rentals.Length;
            }
        }

        public bool Load()
        {
            return _storage.Load(this);
        }

        public bool Refresh()
        {
            try
            {
                DataStore latest = new DataStore(_storage);
                if (!latest.Load()) return false;
                Rates = latest.Rates;
                EquipmentRates = latest.EquipmentRates;
                EquipmentRateBases = latest.EquipmentRateBases;
                Accounts = latest.Accounts;
                Transactions = latest.Transactions;
                TransactionCount = latest.TransactionCount;
                Rentals = latest.Rentals;
                RentalCount = latest.RentalCount;
                Inventory = latest.Inventory;
                return true;
            }
            catch (Exception ex)
            {
                ConsoleHelper.Error("CSV reload failed. No changes loaded: " + ex.Message);
                return false;
            }
        }

        public void Save()
        {
            try
            {
                _storage.Save(this);
            }
            catch (Exception ex)
            {
                ConsoleHelper.Error("Could not save the data files: " + ex.Message);
            }
        }

        public void AddTransaction(Transaction t)
        {
            Transactions[TransactionCount] = t;
            TransactionCount++;
        }

        public void AddRental(Rental r)
        {
            Rentals[RentalCount] = r;
            RentalCount++;
        }

        public void Complete(Transaction t)
        {
            t.ReceiptNo = "PB-" + (TransactionCount + 1).ToString("D6");   
            AddTransaction(t);

            for (int i = 0; i < t.ServiceCount; i++)
            {
                Service s = t.Services[i];
                AddRental(new Rental(RentalCount + 1, t.ReceiptNo, s.Item, s.StockUnits, s.RenterName, t.Date));
            }
        }

        public bool VoidTransaction(Transaction transaction, string reason, string adminName, bool itemsVerified)
        {
            if (transaction == null || transaction.IsVoided || string.IsNullOrWhiteSpace(reason)) return false;

            bool hasRentals = false;
            for (int i = 0; i < RentalCount; i++)
            {
                Rental r = Rentals[i];
                if (!r.ReceiptNo.Equals(transaction.ReceiptNo, StringComparison.OrdinalIgnoreCase)) continue;
                hasRentals = true;
                if (r.IsCancelled || r.LostQty != 0 || r.DamagedQty != 0) return false;
            }
            if (hasRentals && !itemsVerified) return false;

            for (int i = 0; i < RentalCount; i++)
                if (Rentals[i].ReceiptNo.Equals(transaction.ReceiptNo, StringComparison.OrdinalIgnoreCase))
                    Rentals[i].IsCancelled = true;

            transaction.IsVoided = true;
            transaction.VoidReason = reason;
            transaction.VoidedBy = adminName;
            transaction.VoidedAt = DateTime.Now.ToString("yyyy-MM-dd HH:mm:ss");
            try
            {
                if (hasRentals) _storage.SaveRentalRecords(this);
                _storage.SaveTransactionRecords(this);
                return true;
            }
            catch (Exception ex)
            {
                transaction.IsVoided = false;
                transaction.VoidReason = "";
                transaction.VoidedBy = "";
                transaction.VoidedAt = "";
                for (int i = 0; i < RentalCount; i++)
                    if (Rentals[i].ReceiptNo.Equals(transaction.ReceiptNo, StringComparison.OrdinalIgnoreCase))
                        Rentals[i].IsCancelled = false;
                try { if (hasRentals) _storage.SaveRentalRecords(this); }
                catch (Exception rollbackEx) { ConsoleHelper.Error("Rental rollback failed: " + rollbackEx.Message); }
                ConsoleHelper.Error("Transaction could not be voided: " + ex.Message);
                return false;
            }
        }

        public Transaction FindTransaction(string receiptNo)
        {
            for (int i = 0; i < TransactionCount; i++)
            {
                if (Transactions[i].ReceiptNo.ToUpper() == receiptNo.ToUpper())
                    return Transactions[i];
            }
            return null;
        }
    }
}
