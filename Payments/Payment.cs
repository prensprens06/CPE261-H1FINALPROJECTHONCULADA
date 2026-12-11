using System;

namespace PalitonBeach
{
    public abstract class Payment
    {
        protected Payment(string method, decimal amountDue)
        {
            Method = method;     
            AmountDue = amountDue;
        }

        public string Method { get; private set; }
        public decimal AmountDue { get; private set; }

        public abstract decimal Change { get; }
        public abstract string[] ReceiptLines();
    }
}
