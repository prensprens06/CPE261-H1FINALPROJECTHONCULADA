using System;

namespace PalitonBeach
{
    public class Rider
    {
        public Rider(string name, int age, string eligibility = "None", string idNumber = "", decimal discountGiven = 0m)
        {
            Name = name;
            Age = age;
            Eligibility = eligibility;
            IdNumber = idNumber;
            DiscountGiven = discountGiven;
        }

        public string Name { get; private set; }
        public int Age { get; private set; }
        public string Eligibility { get; private set; }
        public string IdNumber { get; private set; }
        public decimal DiscountGiven { get; private set; }
    }
}
