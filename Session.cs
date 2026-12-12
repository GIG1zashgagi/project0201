using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using BuildMart.Models;

namespace BuildMart
{
    public static class Session
    {
        public const string RoleAdmin = "Администратор";
        public const string RoleManager = "Менеджер";
        public const string RoleClient = "Авторизированный клиент";

        public static User CurrentUser { get; set; }

        public static string DisplayName
        {
            get { return CurrentUser == null ? "Гость" : CurrentUser.FullName; }
        }

        public static bool IsAdmin
        {
            get { return CurrentUser != null && CurrentUser.RoleName == RoleAdmin; }
        }

        public static bool IsManager
        {
            get { return CurrentUser != null && CurrentUser.RoleName == RoleManager; }
        }
    }
}
