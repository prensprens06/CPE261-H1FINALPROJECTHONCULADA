using System;

namespace PalitonBeach
{
    public class AnnualReport : Report
    {
        private int _year;

        public AnnualReport(DataStore store, int year) : base(store)
        {
            _year = year;
        }

        public override string Title
        {
            get { return "ANNUAL REPORT - " + _year; }
        }

        private ReportTotals _displayTotals;
        private ReportTotals[] _displayRows;
        private string[] _displayLabels;

        public void Display()
        {
            Build();
            BeginReportScreen();
            DisplayTables(_displayTotals, "Monthly breakdown", _displayLabels, _displayRows);
            DisplayCharts(_displayTotals, "Monthly Income Trend", _displayLabels, _displayRows);
        }

        public override string Build()
        {
            ReportTotals all = new ReportTotals();
            ReportTotals[] months = new ReportTotals[12];
            string[] labels = new string[12];
            for (int m = 0; m < 12; m++)
            {
                months[m] = new ReportTotals();
                labels[m] = new DateTime(_year, m + 1, 1).ToString("MMMM");
            }

            for (int i = 0; i < Store.TransactionCount; i++)
            {
                Transaction t = Store.Transactions[i];
                if (t.Date.Year == _year)
                {
                    all.AddTransaction(t);
                    months[t.Date.Month - 1].AddTransaction(t);
                }
            }

            for (int i = 0; i < Store.RentalCount; i++)
            {
                Rental r = Store.Rentals[i];
                if (r.Date.Year == _year)
                {
                    all.AddRental(r);
                    months[r.Date.Month - 1].AddRental(r);
                }
            }

            _displayTotals = all;
            _displayRows = months;
            _displayLabels = labels;
            return TotalsText(all) + "\n" + BreakdownText("Monthly breakdown", labels, months);
        }
    }
}
