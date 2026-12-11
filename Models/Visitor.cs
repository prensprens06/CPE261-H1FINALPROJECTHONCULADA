using System;

namespace PalitonBeach
{
    public class Visitor
    {
        private string _name = "";
        private int _age;

        public Visitor()
        {
            IdNumber = "";
        }

        public string Name
        {
            get { return _name; }
            set
            {
                if (value == null || value.Trim() == "")
                    throw new ArgumentException("Name cannot be empty.");
                _name = value.Trim();
            }
        }

        public int Age
        {
            get { return _age; }
            set
            {
                if (value < 0 || value > 120)
                    throw new ArgumentException("Age must be from 0 to 120.");
                _age = value;
            }
        }

        public string Sex { get; set; }       
        public string Origin { get; set; }    
        public string Place { get; set; }
        public bool IsSenior { get { return Age >= 60; } set { /* Senior status is determined by age. */ } }
        public bool IsPwd { get; set; }
        public string IdNumber { get; set; }
        public decimal FeeCharged { get; set; } 

        public string Category
        {
            get
            {
                if (_age <= 2) return "Infant";
                if (_age >= 60) return "Senior";
                if (IsPwd) return "PWD";
                if (_age <= 12) return "Child";
                return "Regular/Adult";
            }
        }

        public bool NeedsId
        {
            get { return Category == "Senior" || Category == "PWD"; }
        }

        public void ApplyFee(Rates rates)
        {
            FeeCharged = rates.GetEntranceFee(Category);
        }
    }
}
