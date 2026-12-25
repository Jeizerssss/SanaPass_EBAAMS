using System;
using System.Linq;

namespace SanaPass_EBAAMS.Services
{
    // Who is signed in. Services check this before doing protected work.
    public static class Access
    {
        public const string Admin = "Admin";
        public const string Staff = "Staff";
        public const string Borrower = "Borrower";

        public static string Role { get; private set; }
        public static int EmployeeID { get; private set; }
        public static int UserID { get; private set; }

        public static void SignIn(string role, int employeeID = 0, int userID = 0)
        {
            Role = role;
            EmployeeID = employeeID;
            UserID = userID;
        }

        public static void SignOut()
        {
            SignIn(null);
        }

        public static void Require(params string[] roles)
        {
            if (!roles.Contains(Role))
            {
                throw new UnauthorizedAccessException("Your account is not allowed to do this.");
            }
        }
    }
}
