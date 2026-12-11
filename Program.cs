using System;
using System.IO;
using Spectre.Console;

namespace PalitonBeach
{
    public class Program
    {
        
        public static void Main(string[] args)
        {
            
            string dataFolder = Path.Combine(AppDomain.CurrentDomain.BaseDirectory, "data");
            DataStore store = new DataStore(new FileStorage(dataFolder));

            ShowWelcomeSignage();

            try
            {
                store.Load();
            }
            catch (Exception ex)
            {
                ConsoleHelper.Error("The saved data could not be read: " + ex.Message);
                Console.WriteLine("Fix or delete the files in " + dataFolder + " and run the program again.");
                return;
            }

            
            if (!store.Accounts.HasAccounts)
            {
                Register(store);
                store.Save();
                ClearScreenAndScrollback();
            }

           
            while (true)
            {
                Account user = Login(store);
                if (user == null)
                {
                    Console.WriteLine("Goodbye!");
                    return;
                }

                if (user.Role == "Admin")
                    new AdminMenu(store, user).Run();
                else
                    new TellerMenu(store, user).Run();
            }
        }

        private static void ClearScreenAndScrollback()
        {
            Console.Clear();
            try
            {
                Console.Write("\x1b[3J\x1b[H\x1b[2J");
            }
            catch
            {
            }
        }

        private static void ShowWelcomeSignage()
        {
            ClearScreenAndScrollback();
            Console.WriteLine();

            int termWidth = 80;
            try
            {
                if (Console.WindowWidth > 40)
                    termWidth = Console.WindowWidth;
            }
            catch
            {
            }

            var figlet = new FigletText("PALITON BEACH")
                .Color(Color.Aqua)
                .Centered();

            var banner = new Grid();
            banner.AddColumn(new GridColumn().Width(termWidth - 8).Centered());
            banner.AddRow(figlet);
            banner.AddRow(new Markup("[bold yellow]VISITOR & RENTAL MANAGEMENT SYSTEM[/]").Centered());
            banner.AddRow(new Markup("[white]San Juan, Siquijor[/]").Centered());
            banner.AddRow(new Text(""));
            banner.AddRow(new Markup("[dim]Welcome! Please press Enter to continue.[/]").Centered());

            var panel = new Panel(banner)
                .Border(BoxBorder.Double)
                .BorderColor(Color.Aqua)
                .Padding(2, 1, 2, 1);

            var outer = new Grid();
            outer.AddColumn(new GridColumn().Width(termWidth - 2).Centered());
            outer.AddRow(panel);

            AnsiConsole.Write(outer);
            ConsoleHelper.Pause();
        }

        private static void Register(DataStore store)
        {
            ClearScreenAndScrollback();
            ConsoleHelper.Header("ACCOUNT REGISTRATION");
            Console.WriteLine("First run: register the Admin account and the Teller account.");
            Console.WriteLine("(Username: at least 3 letters or numbers. Password: at least 6 characters.)");

            Console.WriteLine();
            ConsoleHelper.Header("ADMIN ACCOUNT");
            string adminName = ConsoleHelper.ReadUsername("Username: ", null);
            string adminPass = ConsoleHelper.ReadNewPassword("Password: ", null);
            AdminAccount admin = new AdminAccount(adminName, adminPass);
            admin.FullName = adminName;

            Console.WriteLine();
            ClearScreenAndScrollback();
            ConsoleHelper.Header("TELLER ACCOUNT");
            string tellerName = ConsoleHelper.ReadUsername("Username: ", admin);
            string tellerPass = ConsoleHelper.ReadNewPassword("Password: ", admin);
            TellerAccount teller = new TellerAccount(tellerName, tellerPass);
            teller.FullName = tellerName;

            store.Accounts.Register(admin, teller);
            Console.WriteLine();
            Console.WriteLine("Registration complete. Please log in.");
            ConsoleHelper.Pause();
        }

        private static string ReadSessionName(string role)
        {
            while (true)
            {
                string name = ConsoleHelper.Prompt("Enter " + role + " Full Name: ").Trim();
                if (name.Length >= 2 && !name.Contains(",")) return name;
                ConsoleHelper.Error("Enter a full name (at least 2 characters, no commas).");
            }
        }

        private static Account Login(DataStore store)
        {
            ClearScreenAndScrollback();
            ConsoleHelper.Header("LOGIN");

            Console.WriteLine("(Type EXIT as the username to close the program.)");
            Console.WriteLine();

            int attempts = 0;
            while (attempts < 3)
            {
                string username = ConsoleHelper.Prompt("Username: ");
                if (username.ToUpper() == "EXIT")
                    return null;
                string password = ConsoleHelper.Prompt("Password: ");

                Account account = store.Accounts.FindByUsername(username);
                if (account != null && account.CheckPassword(password))
                {
                    ClearScreenAndScrollback();
                    ConsoleHelper.Header(account.Role == "Admin" ? "ADMIN INFORMATION" : "TELLER INFORMATION");
                    account.FullName = ReadSessionName(account.Role);
                    Console.WriteLine("Login successful!");
                    return account;
                }

                attempts++;
                ConsoleHelper.Error("Wrong username or password.");
                Console.WriteLine();
            }

            Console.WriteLine("Too many wrong attempts. The program will close.");
            return null;
        }
    }
}
