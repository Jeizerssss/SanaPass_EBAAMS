using SanaPass_EBAAMS.Helpers;
using SanaPass_EBAAMS.Interfaces;
using SanaPass_EBAAMS.Models;
using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using System.Threading.Tasks;

namespace SanaPass_EBAAMS.Services
{
    public class UserService : IUserService
    {
        private readonly IUserRepository _userRepository;

        public UserService(IUserRepository userRepository)
        {
            _userRepository = userRepository ?? throw new ArgumentNullException(nameof(userRepository));
        }

        public User authenticate(string username, string password)
        {
            if (string.IsNullOrWhiteSpace(username) || string.IsNullOrWhiteSpace(password))
            {
                return null;
            }

            return _userRepository.validateLogin(username, password);
        }

        public bool updateProfile(int userID, string uFName, string uMName, string uLName, string uEmail, string uContactNumber)
        {
            var user = _userRepository.getById(userID);
            if (user == null)
            {
                return false;
            }

            // Update user profile properties
            user.uFName = uFName;
            user.uMName = uMName;
            user.uLName = uLName;
            user.uEmail = uEmail;
            user.uContactNumber = uContactNumber;

            return _userRepository.update(user);
        }

        public bool changePassword(
            int userID,
            string currentPassword,
            string newPassword)
        {
            if (userID <= 0 ||
                string.IsNullOrWhiteSpace(currentPassword) ||
                string.IsNullOrWhiteSpace(newPassword))
            {
                return false;
            }

            var user = _userRepository.getById(userID);

            if (user == null ||
                !PasswordHelper.VerifyPassword(
                    currentPassword,
                    user.password))
            {
                return false;
            }

            user.password = PasswordHelper.HashPassword(newPassword);

            return _userRepository.update(user);
        }

        // Administrators edit accounts; a new password is optional.
        public bool manageAccount(User user, string newPassword)
        {
            Access.Require(Access.Admin);

            if (user == null) return false;

            // Administrators cannot disable or demote their own account.
            if (user.userID == Access.UserID &&
                (user.uStatus != "Active" || user.uRole != "Employee"))
            {
                return false;
            }

            if (!string.IsNullOrEmpty(newPassword))
            {
                if (newPassword.Length < 8) return false;
                user.password = PasswordHelper.HashPassword(newPassword);
            }

            return _userRepository.update(user);
        }

        public bool registerUser(User user)
        {
            if (user == null) return false;

            // Check if username is already taken
            var existingUser = _userRepository.getByUsername(user.username);
            if (existingUser != null)
            {
                return false; // Username already exists
            }

            return _userRepository.add(user);
        }
    }
}
