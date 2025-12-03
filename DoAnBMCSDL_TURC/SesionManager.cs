using System;
using System.Collections.Generic;

namespace DoAnBMCSDL_TURC
{
    public static class SessionManager
    {
        private static Dictionary<string, object> sessionData = new Dictionary<string, object>();

        public static void Set(string key, object value)
        {
            if (sessionData.ContainsKey(key))
                sessionData[key] = value;
            else
                sessionData.Add(key, value);
        }

        public static T Get<T>(string key)
        {
            if (sessionData.ContainsKey(key))
                return (T)sessionData[key];
            return default(T);
        }

        public static bool Contains(string key)
        {
            return sessionData.ContainsKey(key);
        }

        public static void Remove(string key)
        {
            if (sessionData.ContainsKey(key))
                sessionData.Remove(key);
        }

        public static void Clear()
        {
            sessionData.Clear();
        }

        // Các thuộc tính thường dùng
        public static string MaNV
        {
            get => Get<string>("MaNV");
            set => Set("MaNV", value);
        }

        public static string TenNV
        {
            get => Get<string>("TenNV");
            set => Set("TenNV", value);
        }

        public static string VaiTro
        {
            get => Get<string>("VaiTro");
            set => Set("VaiTro", value);
        }

        public static bool IsAdmin
        {
            get => Get<bool>("IsAdmin");
            set => Set("IsAdmin", value);
        }

        public static DateTime LoginTime
        {
            get => Get<DateTime>("LoginTime");
            set => Set("LoginTime", value);
        }

        public static void InitializeSession(string maNV, string tenNV, string vaiTro)
        {
            Clear();
            MaNV = maNV;
            TenNV = tenNV;
            VaiTro = vaiTro;
            IsAdmin = (vaiTro == "ADMIN");
            LoginTime = DateTime.Now;
        }
    }
}