using System;

namespace PalitonBeach
{
    public class AccountManager
    {
        public AdminAccount Admin 
        { 
            get; 
            private set; 
        }
        public TellerAccount Teller 
        { 
            get; 
            private set; 
        }

        public bool HasAccounts
        {
            get 
            { 
                return Admin != null; 
            }
        }

        public void Register(AdminAccount admin, TellerAccount teller)
        {
            Admin = admin;
            Teller = teller;
        }

        public void SetTeller(TellerAccount teller)
        {
            Teller = teller;
        }

        public Account FindByUsername(string username)
        {
            if (Admin != null && Admin.Username.ToLower() == username.ToLower())
                return Admin;
            if (Teller != null && Teller.Username.ToLower() == username.ToLower())
                return Teller;
            return null;
        }

        public static string ValidateUsername(string username, Account other)
        {
            if (username.Length < 3)
                return "Username must have at least 3 characters.";
            foreach (char c in username)
            {
                if (!char.IsLetterOrDigit(c))
                    return "Username can only have letters and numbers (no spaces or symbols).";
            }
            if (other != null && other.Username.ToLower() == username.ToLower())
                return "Username is already used by the other account.";
            return null;
        }

        public static string ValidatePassword(string password, Account other)
        {
            if (password.Length < 6)
                return "Password must have at least 6 characters.";
            if (other != null && other.CheckPassword(password))
                return "Password must be different from the other account's password.";
            return null;
        }
    }
}
