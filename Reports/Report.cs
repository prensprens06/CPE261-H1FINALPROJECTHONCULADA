using System;
using System.Collections.Generic;
using Spectre.Console;

namespace PalitonBeach
{
    public abstract class Report
    {
        protected DataStore Store;

        protected Report(DataStore store)
        {
            Store = store;
        }

        public abstract string Title { get; }
        public abstract string Build();

        protected sealed class ChartBarItem
        {
            public string Label { get; }
            public decimal Value { get; }
            public string DisplayValue { get; }
            public string ColorName { get; }

            public ChartBarItem(string label, decimal value, string displayValue, string colorName)
            {
                Label = label;
                Value = value;
                DisplayValue = displayValue;
                ColorName = colorName;
            }
        }

        // Clears both visible viewport and terminal scrollback buffer so old reports never remain when scrolling up,
        // then prints the Paliton Beach header signage + specific report title.
        protected void BeginReportScreen()
        {
            Console.Clear();
            try
            {
                Console.Write("\x1b[3J\x1b[H\x1b[2J");
            }
            catch
            {
                // Ignore if terminal does not support ANSI scrollback escape sequences.
            }

            const int width = 84;
            string line = new string('=', width);
            Console.WriteLine();
            Console.WriteLine(line);
            Console.WriteLine(ConsoleHelper.Center("PALITON BEACH MANAGEMENT SYSTEM - SAN JUAN, SIQUIJOR", width));
            Console.WriteLine(ConsoleHelper.Center(Title.ToUpperInvariant(), width));
            Console.WriteLine(line);
            Console.WriteLine();
        }

        // Display reports as Spectre.Console tables; keep Build() for compatibility.
        protected void DisplayTables(ReportTotals totals, string heading, string[] labels, ReportTotals[] rows)
        {
            var overview = NewTable("Category", "Count");
            overview.AddRow("Transactions", totals.Transactions.ToString());
            overview.AddRow("Visitors (total)", totals.TotalVisitors.ToString());
            overview.AddRow("Infant", totals.Infants.ToString());
            overview.AddRow("Child", totals.Children.ToString());
            overview.AddRow("Regular/Adult", totals.Adults.ToString());
            overview.AddRow("Senior", totals.Seniors.ToString());
            overview.AddRow("PWD", totals.Pwds.ToString());
            overview.AddRow("Local", totals.Local.ToString());
            overview.AddRow("Foreign", totals.Foreign.ToString());
            Spectre.Console.AnsiConsole.Write(overview);
            Console.WriteLine();

            Console.WriteLine("REVENUE BY SOURCE (AFTER DISCOUNTS)");
            var revenue = NewTable("Source", "Revenue");
            revenue.AddRow("Entrance Fees", ConsoleHelper.Money(totals.Entrance));
            revenue.AddRow("Cottages", ConsoleHelper.Money(totals.Cottages));
            revenue.AddRow("Kayaks", ConsoleHelper.Money(totals.Kayaks));
            revenue.AddRow("Life Jackets", ConsoleHelper.Money(totals.LifeJackets));
            revenue.AddRow("Banana Boat", ConsoleHelper.Money(totals.BananaBoats));
            Spectre.Console.AnsiConsole.Write(revenue);
            Console.WriteLine();

            Console.WriteLine("FINANCIAL SUMMARY");
            var financial = NewTable("Description", "Amount");
            financial.AddRow("Discounts given", ConsoleHelper.Money(totals.Discounts));
            financial.AddRow("VAT (included)", ConsoleHelper.Money(totals.Vat));
            Spectre.Console.AnsiConsole.Write(financial);
            Console.WriteLine();

            Console.WriteLine("RENTAL SUMMARY");
            var rentals = NewTable("Rental Status", "Quantity");
            rentals.AddRow("Rentals not returned", totals.NotReturned.ToString());
            rentals.AddRow("Items lost", totals.Lost.ToString());
            Spectre.Console.AnsiConsole.Write(rentals);
            Console.WriteLine();

            Console.WriteLine("TOTALS PER PAYMENT METHOD");
            var payments = NewTable("Payment method", "Amount");
            payments.AddRow("Cash", ConsoleHelper.Money(totals.Cash));
            payments.AddRow("GCash", ConsoleHelper.Money(totals.GCash));
            payments.AddRow("Maya", ConsoleHelper.Money(totals.Maya));
            payments.AddRow("GRAND TOTAL", ConsoleHelper.Money(totals.GrandTotal));
            Spectre.Console.AnsiConsole.Write(payments);
            Console.WriteLine();

            Console.WriteLine(heading.ToUpperInvariant());
            var breakdown = NewTable("Period", "Transactions", "Visitors", "Income");
            for (int i = 0; i < rows.Length; i++)
                breakdown.AddRow(labels[i], rows[i].Transactions.ToString(),
                    rows[i].TotalVisitors.ToString(), ConsoleHelper.Money(rows[i].GrandTotal));
            Spectre.Console.AnsiConsole.Write(breakdown);
        }

        // Renders a uniform, fixed-width horizontal bar chart panel with strict one-line labels.
        protected static void RenderUniformBarChart(string panelHeader, string headerColor, string subTitle, List<ChartBarItem> items, int maxBarWidth = 34)
        {
            const int panelWidth = 84;
            const int labelColWidth = 24;
            const int barColWidth = 56;

            decimal maxValue = 0m;
            foreach (var item in items)
            {
                if (item.Value > maxValue)
                    maxValue = item.Value;
            }

            var container = new Grid();
            container.AddColumn(new GridColumn().Width(panelWidth - 4).NoWrap());

            if (!string.IsNullOrWhiteSpace(subTitle))
            {
                container.AddRow(new Markup($"[bold white]{Markup.Escape(subTitle)}[/]"));
                container.AddRow(new Text(""));
            }

            var grid = new Grid();
            grid.AddColumn(new GridColumn().Width(labelColWidth).LeftAligned().NoWrap());
            grid.AddColumn(new GridColumn().Width(barColWidth).LeftAligned().NoWrap());

            foreach (var item in items)
            {
                int barLength = 0;
                if (item.Value > 0m && maxValue > 0m)
                {
                    barLength = (int)Math.Round((item.Value / maxValue) * maxBarWidth, MidpointRounding.AwayFromZero);
                    if (barLength < 1)
                        barLength = 1;
                }

                string escapedValue = Markup.Escape(item.DisplayValue);
                string barMarkup = barLength > 0
                    ? $"[{item.ColorName}]{new string('█', barLength)}[/] [bold white]{escapedValue}[/]"
                    : $"[bold white]{escapedValue}[/]";

                grid.AddRow(
                    new Markup($"[white]{Markup.Escape(item.Label)}[/]"),
                    new Markup(barMarkup)
                );
            }

            container.AddRow(grid);
            container.AddRow(new Text(""));

            var panel = new Panel(container)
                .Header($" [bold {headerColor}]{Markup.Escape(panelHeader)}[/] ")
                .Border(BoxBorder.Rounded)
                .BorderColor(Color.Grey)
                .Padding(1, 0, 1, 0);

            AnsiConsole.Write(panel);
            Console.WriteLine();
        }

        // Display uniform horizontal bar graphs for all analytics sections inside Generate Reports.
        protected void DisplayCharts(ReportTotals totals, string periodHeading, string[] labels, ReportTotals[] rows)
        {
            Console.WriteLine();
            AnsiConsole.MarkupLine("[bold aqua]" + new string('=', 84) + "[/]");
            AnsiConsole.MarkupLine("[bold aqua]" + ConsoleHelper.Center("VISUAL ANALYTICS", 84) + "[/]");
            AnsiConsole.MarkupLine("[bold aqua]" + new string('=', 84) + "[/]");
            Console.WriteLine();

            // 1. Revenue by Source
            RenderUniformBarChart(
                "REVENUE BY SOURCE",
                "yellow",
                "Net Revenue per Source (PHP)",
                new List<ChartBarItem>
                {
                    new ChartBarItem("Entrance Fees", totals.Entrance, totals.Entrance.ToString("N2"), "green"),
                    new ChartBarItem("Cottages", totals.Cottages, totals.Cottages.ToString("N2"), "aqua"),
                    new ChartBarItem("Kayaks", totals.Kayaks, totals.Kayaks.ToString("N2"), "yellow"),
                    new ChartBarItem("Life Jackets", totals.LifeJackets, totals.LifeJackets.ToString("N2"), "blue"),
                    new ChartBarItem("Banana Boat", totals.BananaBoats, totals.BananaBoats.ToString("N2"), "fuchsia")
                });

            // 2. Payment Method Share
            RenderUniformBarChart(
                "PAYMENT METHOD SHARE",
                "green",
                "Total Collections per Payment Method (PHP)",
                new List<ChartBarItem>
                {
                    new ChartBarItem("Cash", totals.Cash, "PHP " + totals.Cash.ToString("N2"), "green"),
                    new ChartBarItem("GCash", totals.GCash, "PHP " + totals.GCash.ToString("N2"), "blue"),
                    new ChartBarItem("Maya", totals.Maya, "PHP " + totals.Maya.ToString("N2"), "aqua")
                });

            // 3. Visitor Demographics
            RenderUniformBarChart(
                "VISITOR DEMOGRAPHICS",
                "aqua",
                "Visitor Frequency per Category",
                new List<ChartBarItem>
                {
                    new ChartBarItem("Infant", totals.Infants, totals.Infants.ToString("N0"), "cyan1"),
                    new ChartBarItem("Child", totals.Children, totals.Children.ToString("N0"), "green"),
                    new ChartBarItem("Regular/Adult", totals.Adults, totals.Adults.ToString("N0"), "yellow"),
                    new ChartBarItem("Senior", totals.Seniors, totals.Seniors.ToString("N0"), "orange1"),
                    new ChartBarItem("PWD", totals.Pwds, totals.Pwds.ToString("N0"), "fuchsia")
                });

            // 4. Visitor Origin Share
            RenderUniformBarChart(
                "VISITOR ORIGIN SHARE",
                "blue",
                "Visitor Frequency by Origin",
                new List<ChartBarItem>
                {
                    new ChartBarItem("Local", totals.Local, totals.Local.ToString("N0") + " pax", "green"),
                    new ChartBarItem("Foreign", totals.Foreign, totals.Foreign.ToString("N0") + " pax", "yellow")
                });

            // 5. Period Income Trend (Weekly for MonthlyReport, Monthly for AnnualReport)
            if (rows != null && labels != null && rows.Length > 0)
            {
                string[] palette = { "green", "aqua", "yellow", "blue", "fuchsia", "orange1" };
                var trendItems = new List<ChartBarItem>();
                for (int i = 0; i < rows.Length; i++)
                {
                    trendItems.Add(new ChartBarItem(
                        labels[i],
                        rows[i].GrandTotal,
                        rows[i].GrandTotal.ToString("N2"),
                        palette[i % palette.Length]));
                }

                RenderUniformBarChart(
                    periodHeading.ToUpperInvariant(),
                    "magenta",
                    periodHeading + " (PHP)",
                    trendItems);
            }
        }

        protected static Spectre.Console.Table NewTable(params string[] columns)
        {
            var table = new Spectre.Console.Table { Border = Spectre.Console.TableBorder.Rounded };
            foreach (string column in columns) table.AddColumn(column);
            return table;
        }

        protected string TotalsText(ReportTotals r)
        {
            string text = "";
            text += "Transactions          : " + r.Transactions + "\n";
            text += "Visitors (total)      : " + r.TotalVisitors + "\n";
            text += "  Infant            : " + r.Infants + "\n";
            text += "  Child             : " + r.Children + "\n";
            text += "  Regular/Adult     : " + r.Adults + "\n";
            text += "  Senior            : " + r.Seniors + "\n";
            text += "  PWD               : " + r.Pwds + "\n";
            text += "  Local             : " + r.Local + "\n";
            text += "  Foreign           : " + r.Foreign + "\n";
            text += "\n";
            text += "Income per source (after discounts)\n";
            text += "  Entrance Fees     : " + ConsoleHelper.Money(r.Entrance) + "\n";
            text += "  Cottages          : " + ConsoleHelper.Money(r.Cottages) + "\n";
            text += "  Kayaks            : " + ConsoleHelper.Money(r.Kayaks) + "\n";
            text += "  Life Jackets      : " + ConsoleHelper.Money(r.LifeJackets) + "\n";
            text += "  Banana Boat       : " + ConsoleHelper.Money(r.BananaBoats) + "\n";
            text += "Discounts given       : " + ConsoleHelper.Money(r.Discounts) + "\n";
            text += "Rentals not returned  : " + r.NotReturned + " item(s)\n";
            text += "Items lost            : " + r.Lost + "\n";
            text += "\n";
            text += "Totals per payment method\n";
            text += "  Cash              : " + ConsoleHelper.Money(r.Cash) + "\n";
            text += "  GCash             : " + ConsoleHelper.Money(r.GCash) + "\n";
            text += "  Maya              : " + ConsoleHelper.Money(r.Maya) + "\n";
            text += "GRAND TOTAL           : " + ConsoleHelper.Money(r.GrandTotal) + "\n";
            text += "VAT (included)        : " + ConsoleHelper.Money(r.Vat) + "\n";
            return text;
        }

        protected string BreakdownText(string heading, string[] labels, ReportTotals[] rows)
        {
            int periodWidth = 22;
            int transactionsWidth = 14;
            int visitorsWidth = 10;
            int incomeWidth = 18;

            string border = "+" + new string('-', periodWidth + 2)
                + "+" + new string('-', transactionsWidth + 2)
                + "+" + new string('-', visitorsWidth + 2)
                + "+" + new string('-', incomeWidth + 2) + "+";

            string text = heading + "\n" + border + "\n";
            text += "| " + "Period".PadRight(periodWidth)
                + " | " + ConsoleHelper.Center("Transactions", transactionsWidth)
                + " | " + ConsoleHelper.Center("Visitors", visitorsWidth)
                + " | " + ConsoleHelper.Center("Income", incomeWidth) + " |\n";
            text += border + "\n";

            for (int i = 0; i < rows.Length; i++)
            {
                text += "| " + labels[i].PadRight(periodWidth)
                    + " | " + ConsoleHelper.Center(rows[i].Transactions.ToString(), transactionsWidth)
                    + " | " + ConsoleHelper.Center(rows[i].TotalVisitors.ToString(), visitorsWidth)
                    + " | " + ConsoleHelper.Center(ConsoleHelper.Money(rows[i].GrandTotal), incomeWidth)
                    + " |\n";
            }
            text += border + "\n";
            return text;
        }
    }
}
