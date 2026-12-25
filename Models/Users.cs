using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using System.Threading.Tasks;

namespace SanaPass_EBAAMS.Models
{
    public class User
    {
        public int userID { get; set; }
        public string username { get; set; }
        public string password { get; set; }
        public string uLName { get; set; }
        public string uFName { get; set; }
        public string uMName { get; set; }
        public string uEmail { get; set; }
        public string uContactNumber { get; set; }
        public string uRole { get; set; }

        // For screens only; the database keeps the field empty.
        public string EmailDisplay => HasNoEmail ? "Did not provide" : uEmail;

        // "N/A" was typed into some older records to mean the same thing.
        public bool HasNoEmail =>
            string.IsNullOrWhiteSpace(uEmail) ||
            string.Equals(uEmail.Trim(), "N/A", StringComparison.OrdinalIgnoreCase);
        public string uStatus { get; set; }

        // "Admin", "Staff" or "Borrower" for screens; set after loading.
        public string RoleDisplay { get; set; }

        // uRole only says "Employee", so the position decides which kind.
        public string RoleName(string position)
        {
            if (!string.Equals(uRole, "Employee", StringComparison.OrdinalIgnoreCase))
            {
                return uRole;
            }

            return string.Equals(position, "Admin", StringComparison.OrdinalIgnoreCase)
                ? "Admin"
                : "Staff";
        }

        public string ContactDisplay => HasNoContact ? "Did not provide" : uContactNumber;

        public bool HasNoContact =>
            string.IsNullOrWhiteSpace(uContactNumber) ||
            string.Equals(uContactNumber.Trim(), "N/A", StringComparison.OrdinalIgnoreCase);

        public User()
        {
        }
    }
}
