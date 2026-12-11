using System;

namespace PalitonBeach
{
    
    public static class ConsoleHelper
    {
        public static void Header(string title)
        {
            const int width = 62;
            string line = new string('=', width);
            Console.WriteLine();
            Console.WriteLine(line);
            Console.WriteLine(Center(title.ToUpperInvariant(), width));
            Console.WriteLine(line);
            Console.WriteLine();
        }

        public static string Center(string value, int width)
        {
            if (value.Length >= width) return value;
            int left = (width - value.Length) / 2;
            return new string(' ', left) + value.PadRight(width - left);
        }

        
        public static string Money(decimal value)
        {
            return "PHP " + value.ToString("N2");  
        }

        public static void Error(string message)
        {
            Console.WriteLine("  ! " + message);
        }

        
        public static string Prompt(string text)
        {
            Console.Write(text);
            string s = Console.ReadLine();
            if (s == null)
            {
                s = "";
            }
            return s.Trim();
        }

       
        public static string ReadText(string text)
        {
            while (true)
            {
                string s = Prompt(text);
                s = s.Replace(",", " ").Replace(";", " ").Replace(":", " ").Trim();
                if (s.Length > 0)
                {
                    return s;
                }
                Error("This cannot be empty.");
            }
        }

        public static int ReadInt(string text, int min, int max)
        {
            while (true)
            {
                int value;
                if (int.TryParse(Prompt(text), out value))
                {
                    if (value >= min && value <= max) return value;
                    Error("Enter a number from " + min + " to " + max + ".");
                }
                else
                {
                    Error("Invalid input. Enter a whole number.");
                }
            }
        }

        public static decimal ReadDecimal(string text, decimal min, decimal max)
        {
            while (true)
            {
                decimal value;
                if (decimal.TryParse(Prompt(text), out value))
                {
                    if (value >= min && value <= max) return value;
                    Error("Enter an amount from " + min + " to " + max + ".");
                }
                else
                {
                    Error("Invalid input. Enter a number.");
                }
            }
        }

        public static bool YesNo(string text)
        {
            while (true)
            {
                string s = Prompt(text + " (Y/N): ").ToUpper();
                if (s == "Y" || s == "YES")
                {
                    return true;
                }
                if (s == "N" || s == "NO")
                {
                    return false;
                }
                Error("Please enter Y or N.");
            }
        }

        public static void Pause()
        {
            Prompt("\nPress Enter to continue...");
        }

        
        public static string ReadUsername(string label, Account other)
        {
            while (true)
            {
                string name = Prompt(label);
                string error = AccountManager.ValidateUsername(name, other);
                if (error == null) return name;
                Error(error);
            }
        }

        public static string ReadNewPassword(string label, Account other)
        {
            while (true)
            {
                string pass = Prompt(label);
                string error = AccountManager.ValidatePassword(pass, other);
                if (error != null)
                {
                    Error(error);
                    continue;
                }
                string again = Prompt("Type the password again: ");
                if (again != pass)
                {
                    Error("The passwords do not match.");
                    continue;
                }
                return pass;
            }
        }

    }
}
