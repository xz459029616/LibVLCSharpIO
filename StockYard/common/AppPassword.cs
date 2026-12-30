using System;
using System.Configuration;
using System.Windows;

namespace LibVLCSharpLg.common
{
    /// <summary>
    /// 设置窗口登录密码：默认 Stock@2026，直接从 App.config 的 VideoSettingsPassword 读取，
    /// 修改 App.config 中的该值后登录密码同步变更（无需重编译）。
    /// </summary>
    public static class AppPassword
    {
        public const string DefaultPassword = "Stock@2026";
        public const string SettingsPasswordKey = "VideoSettingsPassword";

        /// <summary>每次实时读取 App.config，保证改配置即改密码</summary>
        public static string GetSettingsPassword()
        {
            try
            {
                var config = ConfigurationManager.OpenExeConfiguration(ConfigurationUserLevel.None);
                var entry = config.AppSettings.Settings[SettingsPasswordKey];
                if (entry != null && !string.IsNullOrWhiteSpace(entry.Value))
                {
                    return entry.Value.Trim();
                }
            }
            catch { }

            try
            {
                var cached = ConfigurationManager.AppSettings[SettingsPasswordKey];
                if (!string.IsNullOrWhiteSpace(cached)) return cached.Trim();
            }
            catch { }

            return DefaultPassword;
        }

        /// <summary>校验输入密码是否与 App.config 中配置一致；配置为空时免校验</summary>
        public static bool Validate(string input)
        {
            var expected = GetSettingsPassword();
            if (string.IsNullOrEmpty(expected)) return true;
            return string.Equals((input ?? string.Empty).Trim(), expected, StringComparison.Ordinal);
        }

        /// <summary>弹出登录窗口；验证通过返回 true</summary>
        public static bool TryShowLogin(Window owner = null)
        {
            if (string.IsNullOrEmpty(GetSettingsPassword())) return true;
            var dialog = new PasswordDialog { Owner = owner };
            return dialog.ShowDialog() == true && dialog.IsAuthenticated;
        }
    }
}
