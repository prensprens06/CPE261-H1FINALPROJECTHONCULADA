using System;

namespace PalitonBeach
{
    public class TellerAccount : Account
    {
        public TellerAccount(string username, string password) : base(username, password) { }

        public override string Role
        {
            get 
            { 
                return "Teller"; 
            }
        }
    }
}
