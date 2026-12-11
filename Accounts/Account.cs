using System;

namespace PalitonBeach
{
    public abstract class Account
    {
        protected Account(string username, string password)
        {
            Username = username;
            Password = password;
        }

        public string FullName { get; set; }
        public string Username { get; set; }
        public string Password { get; set; }

        public abstract string Role { get; }

        public void SetPassword(string password)
        {
            Password = password;
        }

        public bool CheckPassword(string password)
        {
            return Password == password;
        }
    }
}
