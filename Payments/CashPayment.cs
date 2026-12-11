using System;

namespace PalitonBeach
{
    public class CashPayment : Payment
    {
        private decimal _tendered;

        public CashPayment(decimal amountDue, decimal tendered): base("Cash", amountDue)
        {
            _tendered = tendered;
        }

        public decimal Tendered
        {
            get { return _tendered; }
        }

        public override decimal Change
        {
            get { return _tendered - AmountDue; }
        }

        public override string[] ReceiptLines()
        {
            string[] lines = new string[3];
            lines[0] = "Payment Method : Cash";
            lines[1] = "Cash Tendered  : " + ConsoleHelper.Money(_tendered);
            lines[2] = "Change         : " + ConsoleHelper.Money(Change);
            return lines;
        }
    }
}
