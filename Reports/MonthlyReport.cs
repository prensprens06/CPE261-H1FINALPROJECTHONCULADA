using System;

namespace PalitonBeach
{
    public class MonthlyReport : Report
    {
        private int _year;
        private int _month;

        public MonthlyReport(DataStore store, int year, int month) : base(store)
        {
            _year = year;
            _month = month;
        }

        public override string Title
        {
            get { return "MONTHLY REPORT - " + new DateTime(_year, _month, 1).ToString("MMMM yyyy"); }
        }

        private ReportTotals _displayTotals;
        private ReportTotals[] _displayRows;
        private string[] _displayLabels;

        public void Display()
        {
            Build();
            BeginReportScreen();
            DisplayTables(_displayTotals, "Weekly breakdown", _displayLabels, _displayRows);
            DisplayCharts(_displayTotals, "Weekly Income Trend", _displayLabels, _displayRows);
        }

        public override string Build()
        {
            int days = DateTime.DaysInMonth(_year, _month);
            int weekCount = (days + 6) / 7;

            ReportTotals all = new ReportTotals();
            ReportTotals[] weeks = new ReportTotals[weekCount];
            string[] labels = new string[weekCount];
            for (int w = 0; w < weekCount; w++)
            {
                weeks[w] = new ReportTotals();
                int first = w * 7 + 1;
                int last = Math.Min(first + 6, days);
                labels[w] = "Week " + (w + 1) + " (days " + first + "-" + last + ")";
            }

            for (int i = 0; i < Store.TransactionCount; i++)
            {
                Transaction t = Store.Transactions[i];
                if (t.Date.Year == _year && t.Date.Month == _month)
                {
                    all.AddTransaction(t);
                    weeks[(t.Date.Day - 1) / 7].AddTransaction(t);
                }
            }

            for (int i = 0; i < Store.RentalCount; i++)
            {
                Rental r = Store.Rentals[i];
                if (r.Date.Year == _year && r.Date.Month == _month)
                {
                    all.AddRental(r);
                    weeks[(r.Date.Day - 1) / 7].AddRental(r);
                }
            }

            _displayTotals = all;
            _displayRows = weeks;
            _displayLabels = labels;
            return TotalsText(all) + "\n" + BreakdownText("Weekly breakdown", labels, weeks);
        }
    }
}
