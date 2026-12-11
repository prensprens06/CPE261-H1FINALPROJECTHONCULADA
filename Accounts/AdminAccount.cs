using System;

namespace PalitonBeach
{
    public class AdminAccount : Account
    {
        public AdminAccount(string username, string password) : base(username, password) { }

        public override string Role
        {
            get 
            { 
                return "Admin"; 
            }
        }
    }
}
