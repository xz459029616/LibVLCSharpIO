using System;
using System.Collections.Generic;
using System.Linq;
using System.Text.RegularExpressions;

namespace LibVLCSharpLg.common
{
    /// <summary>
    /// 中控平台候选摄像头目录：完全从「设置 → 各 Tab 流媒体信息」中按当前大机动态读取，
    /// 程序内不保存任何固定摄像头清单，换项目只需修改设置即可。
    /// </summary>
    public static class PtzCameraCatalog
    {
        public static List<PtzCameraProfile> BuildFromSettings(
            VideoSettings videoSettings,
            PtzPlatformSettings ptzSettings,
            string tabKey,
            double positionMeters = -1)
        {
            var result = new List<PtzCameraProfile>();
            if (videoSettings == null) return result;

            var resolvedTabKey = tabKey;
            if (string.IsNullOrWhiteSpace(resolvedTabKey) || videoSettings.FindTab(resolvedTabKey) == null)
            {
                resolvedTabKey = videoSettings.DefaultTab;
            }
            var tab = videoSettings.FindTab(resolvedTabKey);
            if (tab == null) return result;

            // 只取当前大机对应 Tab 的「设备名称 ↔ 流媒体地址」清单
            foreach (var entry in videoSettings.GetTabCameraEntries(tab.Key, positionMeters))
            {
                var key = PtzCameraProfile.BuildKey(entry.TabKey, entry.DeviceName);
                var vendor = ptzSettings != null
                    ? ptzSettings.GetVendorChoice(key, PtzVendor.Dahua)
                    : PtzVendor.Dahua;

                string port, userName, password;
                ParseUrlCredentials(entry.StreamUrl, out port, out userName, out password);
                var profile = new PtzCameraProfile
                {
                    Key = key,
                    Name = entry.DeviceName,
                    TabKey = entry.TabKey,
                    CellIndex = entry.CellIndex,
                    StreamUrl = entry.StreamUrl,
                    Vendor = vendor,
                    IPAddress = ParseHost(entry.StreamUrl),
                    Port = port,
                    UserName = userName,
                    PassWord = password,
                    Channel = ParseChannel(entry.StreamUrl),
                    Source = entry.Source
                };
                result.Add(profile);
            }

            // 用户在当前大机下手工补充的 SDK 球机（仍归属当前 Tab，不串到其他大机）
            if (ptzSettings != null && ptzSettings.CustomCameras != null)
            {
                foreach (var custom in ptzSettings.CustomCameras)
                {
                    if (custom == null ||
                        !string.Equals(custom.TabKey, tab.Key, StringComparison.OrdinalIgnoreCase))
                    {
                        continue;
                    }
                    var copy = custom.Clone();
                    copy.Key = PtzCameraProfile.BuildKey(copy.TabKey, copy.Name);
                    copy.Vendor = ptzSettings.GetVendorChoice(copy.Key, copy.Vendor);
                    result.Add(copy);
                }
            }

            return result;
        }

        private static string ParseHost(string url)
        {
            try { return new Uri(url).Host; }
            catch { return string.Empty; }
        }

        private static void ParseUrlCredentials(string url, out string port, out string userName, out string password)
        {
            port = string.Empty;
            userName = string.Empty;
            password = string.Empty;
            try
            {
                var uri = new Uri(url);
                port = uri.Port > 0 ? uri.Port.ToString() : string.Empty;
                if (!string.IsNullOrEmpty(uri.UserInfo))
                {
                    var parts = uri.UserInfo.Split(':');
                    userName = Uri.UnescapeDataString(parts[0] ?? string.Empty);
                    if (parts.Length > 1) password = Uri.UnescapeDataString(parts[1] ?? string.Empty);
                }
            }
            catch { }
        }

        private static int ParseChannel(string url)
        {
            var match = Regex.Match(url ?? string.Empty, @"cameraid=[^&]*%24(\d+)", RegexOptions.IgnoreCase);
            if (!match.Success)
            {
                match = Regex.Match(url ?? string.Empty, @"(?:ch|channel)=(\d+)", RegexOptions.IgnoreCase);
            }
            int channel;
            return match.Success && int.TryParse(match.Groups[1].Value, out channel) ? channel : 1;
        }
    }
}
