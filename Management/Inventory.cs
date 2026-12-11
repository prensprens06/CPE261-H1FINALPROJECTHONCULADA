using System;

namespace PalitonBeach
{
    public class Inventory
    {
        public static int ItemCount => _names.Count;
        public const int LowStockLevel = 2;

        private static System.Collections.Generic.List<string> _names = new System.Collections.Generic.List<string> { "Cottage (Small)", "Cottage (Big)", "Kayak", "Life Jacket", "Banana Boat" };
        private System.Collections.Generic.List<int> _total = new System.Collections.Generic.List<int> { 5, 3, 6, 20, 2 };
        private System.Collections.Generic.List<int> _maintenance = new System.Collections.Generic.List<int> { 0, 0, 0, 0, 0 };
        private System.Collections.Generic.List<int> _lost = new System.Collections.Generic.List<int> { 0, 0, 0, 0, 0 };

        private Rental[] _rentals;   

        public Inventory(Rental[] rentals)
        {
            _rentals = rentals;
        }

        public static string ItemName(ItemType item)
        {
            return _names[(int)item];
        }

        public static void ResetNames() { if (_names.Count > 5) _names.RemoveRange(5, _names.Count - 5); }

        public bool AddEquipment(string name, int total)
        {
            name = (name ?? "").Trim();
            if (name.Length == 0 || name.Contains(',') || name.Contains('\n') || total < 0 || ItemCount >= 200)
                return false;
            foreach (string existing in _names)
                if (existing.Equals(name, StringComparison.OrdinalIgnoreCase)) return false;
            _names.Add(name);
            _total.Add(total);
            _maintenance.Add(0);
            _lost.Add(0);
            return true;
        }

        public bool RenameEquipment(ItemType item, string name)
        {
            name = (name ?? "").Trim();
            if ((int)item < 5 || (int)item >= ItemCount || name.Length == 0 || name.Contains(',') || name.Contains('\n')) return false;
            for (int i = 0; i < ItemCount; i++)
                if (i != (int)item && _names[i].Equals(name, StringComparison.OrdinalIgnoreCase)) return false;
            _names[(int)item] = name;
            return true;
        }

        public bool DeleteLastEquipment(ItemType item)
        {
            int i = (int)item;
            if (i < 5 || i != ItemCount - 1 || Out(item) != 0 || Maintenance(item) != 0 || Lost(item) != 0) return false;
            _names.RemoveAt(i); _total.RemoveAt(i); _maintenance.RemoveAt(i); _lost.RemoveAt(i);
            return true;
        }

        public int Total(ItemType item)
        {
            return _total[(int)item];
        }

        public int Out(ItemType item)
        {
            int count = 0;
            for (int i = 0; i < _rentals.Length; i++)
            {
                if (_rentals[i] != null && _rentals[i].Item == item)
                    count += _rentals[i].Outstanding;
            }
            return count;
        }

        public int Available(ItemType item)
        {
            return Total(item) - Out(item) - Maintenance(item) - Lost(item);
        }

        public int Maintenance(ItemType item) { return _maintenance[(int)item]; }
        public int Lost(ItemType item) { return _lost[(int)item]; }

        public bool SetMaintenance(ItemType item, int quantity)
        {
            if (quantity < 0 || quantity > Total(item) - Out(item) - Lost(item)) return false;
            _maintenance[(int)item] = quantity;
            return true;
        }

        public void LoadStatus(ItemType item, int maintenance, int lost)
        {
            if (maintenance < 0 || lost < 0 || ((int)item < 2 && lost != 0) || maintenance + lost + Out(item) > Total(item))
                throw new ArgumentException("Invalid inventory status for " + ItemName(item));
            _maintenance[(int)item] = maintenance;
            _lost[(int)item] = lost;
        }

        public bool IsLow(ItemType item)
        {
            return Available(item) <= LowStockLevel;
        }

        public bool SetTotal(ItemType item, int newTotal)
        {
            if (newTotal < 0 || newTotal < Out(item) + Maintenance(item) + Lost(item))
                return false;
            _total[(int)item] = newTotal;
            return true;
        }

        public bool ReportLost(ItemType item, int quantity)
        {
            if ((int)item < 2 || quantity < 1 || quantity > Available(item)) return false;
            _lost[(int)item] += quantity;
            return true;
        }

        public bool RecoverLost(ItemType item, int quantity, bool needsMaintenance)
        {
            if ((int)item < 2 || quantity < 1 || quantity > Lost(item)) return false;
            _lost[(int)item] -= quantity;
            if (needsMaintenance) _maintenance[(int)item] += quantity;
            return true;
        }

        public void RemoveLost(ItemType item, int qty)
        {
            if (qty < 0 || qty > Total(item) - Maintenance(item) - Lost(item))
                throw new ArgumentException("Invalid lost rental quantity.");
            _lost[(int)item] += qty;
        }
    }
}
