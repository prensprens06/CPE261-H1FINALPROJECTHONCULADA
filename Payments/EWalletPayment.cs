using System;

namespace PalitonBeach
{
    public class EWalletPayment : Payment
    {
        private string _reference;

        public EWalletPayment(string method, decimal amountDue, string reference)
            : base(method, amountDue)
        {
            _reference = reference;
        }

        public string Reference
        {
            get { return _reference; }
        }

        public override decimal Change
        {
            get { return 0m; }
        }

        public static bool IsValidReference(string reference)
        {
            if (reference == null || reference.Trim() == "") return false;
            foreach (char c in reference)
            {
                if (!char.IsLetterOrDigit(c)) return false;
            }
            return true;
        }

        public override string[] ReceiptLines()
        {
            string[] lines = new string[3];
            lines[0] = "Payment Method : E-Wallet (" + Method + ")";
            lines[1] = "Reference No.  : " + _reference;
            lines[2] = "Amount Charged : " + ConsoleHelper.Money(AmountDue);
            return lines;
        }
    }
}
