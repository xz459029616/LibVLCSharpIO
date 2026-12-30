using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Xml.Serialization;

namespace LibVLCSharpLg.common
{
    /// <summary>球机厂商（大华 / 海康威视）</summary>
    public enum PtzVendor
    {
        Dahua = 0,
        Hikvision = 1
    }

    /// <summary>中控平台候选摄像头资料（与厂商 SDK 登录参数一致）</summary>
    public class PtzCameraProfile
    {
        [XmlAttribute("Key")]
        public string Key { get; set; }

        [XmlAttribute("Name")]
        public string Name { get; set; }

        [XmlAttribute("Vendor")]
        public PtzVendor Vendor { get; set; }

        [XmlAttribute("IPAddress")]
        public string IPAddress { get; set; }

        [XmlAttribute("Port")]
        public string Port { get; set; }

        [XmlAttribute("UserName")]
        public string UserName { get; set; }

        [XmlAttribute("PassWord")]
        public string PassWord { get; set; }

        /// <summary>1 基通道号：大华 SDK 调用时转 0 基，海康 SDK 直接使用 1 基</summary>
        [XmlAttribute("Channel")]
        public int Channel { get; set; }

        [XmlAttribute("MachineNo")]
        public string MachineNo { get; set; }

        [XmlAttribute("TabKey")]
        public string TabKey { get; set; }

        [XmlAttribute("CellIndex")]
        public int CellIndex { get; set; }

        /// <summary>设置中与该设备名称一一对应的流媒体地址</summary>
        [XmlAttribute("StreamUrl")]
        public string StreamUrl { get; set; }

        [XmlAttribute("Source")]
        public string Source { get; set; }

        [XmlIgnore]
        public string VendorName
        {
            get { return Vendor == PtzVendor.Hikvision ? "海康威视" : "大华"; }
        }

        [XmlIgnore]
        public string DisplayName
        {
            get
            {
                var name = (Name ?? string.Empty).Trim();
                var ip = (IPAddress ?? string.Empty).Trim();
                var label = string.IsNullOrEmpty(name) ? (string.IsNullOrEmpty(ip) ? "(未命名)" : ip) : name;
                return label + " [" + VendorName + "]";
            }
        }

        /// <summary>
        /// 摄像头唯一标识与厂商无关：同一台设备可以自由指定为大华或海康，
        /// 切换厂商不会导致识别为另一台摄像头而丢失勾选与授权资料。
        /// </summary>
        public static string BuildKey(string tabKey, string deviceName)
        {
            return "TAB-" + (tabKey ?? string.Empty).Trim() + "|" + (deviceName ?? string.Empty).Trim();
        }

        public PtzCameraProfile Clone()
        {
            return new PtzCameraProfile
            {
                Key = Key,
                Name = Name,
                Vendor = Vendor,
                IPAddress = IPAddress,
                Port = Port,
                UserName = UserName,
                PassWord = PassWord,
                Channel = Channel,
                MachineNo = MachineNo,
                TabKey = TabKey,
                CellIndex = CellIndex,
                StreamUrl = StreamUrl,
                Source = Source
            };
        }
    }

    /// <summary>球机授权登录信息（首次确认后锁定，反悔后允许重新填写并持久化）</summary>
    public class PtzAuthProfile
    {
        [XmlAttribute("CameraKey")]
        public string CameraKey { get; set; }

        [XmlAttribute("Vendor")]
        public PtzVendor Vendor { get; set; }

        [XmlAttribute("IPAddress")]
        public string IPAddress { get; set; }

        [XmlAttribute("Port")]
        public string Port { get; set; }

        [XmlAttribute("UserName")]
        public string UserName { get; set; }

        [XmlAttribute("PassWord")]
        public string PassWord { get; set; }

        [XmlAttribute("Channel")]
        public int Channel { get; set; }

        /// <summary>true=已确认并锁定，下次打开仅允许授权登录；false=待填写/已反悔</summary>
        [XmlAttribute("Confirmed")]
        public bool Confirmed { get; set; }

        public PtzAuthProfile Clone()
        {
            return new PtzAuthProfile
            {
                CameraKey = CameraKey,
                Vendor = Vendor,
                IPAddress = IPAddress,
                Port = Port,
                UserName = UserName,
                PassWord = PassWord,
                Channel = Channel,
                Confirmed = Confirmed
            };
        }
    }

    /// <summary>单个摄像头对应的厂商选择（可在确认前自由指定大华/海康并持久化）</summary>
    public class PtzVendorChoice
    {
        [XmlAttribute("Key")]
        public string Key { get; set; }

        [XmlAttribute("Vendor")]
        public PtzVendor Vendor { get; set; }
    }

    /// <summary>
    /// 中控平台持久化设置：球机选择结果（含撤回恢复）、逐台厂商选择、授权登录信息（含锁定与撤回）
    /// 同时写入用户数据目录与程序目录，跨程序目录替换仍保留配置。
    /// </summary>
    [XmlRoot("PtzPlatformSettings")]
    public class PtzPlatformSettings
    {
        public const string FileName = "PtzPlatformSettings.xml";

        [XmlAttribute("PtzSelectionConfirmed")]
        public bool PtzSelectionConfirmed { get; set; }

        /// <summary>已完成球机确认的大机 Tab 列表（按 Tab 独立过滤与撤回）</summary>
        [XmlArray("ConfirmedTabs")]
        [XmlArrayItem("TabKey")]
        public List<string> ConfirmedTabs { get; set; } = new List<string>();

        [XmlArray("ConfirmedPtzCameras")]
        [XmlArrayItem("Camera")]
        public List<PtzCameraProfile> ConfirmedPtzCameras { get; set; } = new List<PtzCameraProfile>();

        [XmlArray("VendorChoices")]
        [XmlArrayItem("Choice")]
        public List<PtzVendorChoice> VendorChoices { get; set; } = new List<PtzVendorChoice>();

        [XmlArray("AuthProfiles")]
        [XmlArrayItem("Auth")]
        public List<PtzAuthProfile> AuthProfiles { get; set; } = new List<PtzAuthProfile>();

        /// <summary>用户在中控平台手工新增的海康/大华球机，随配置长期保存</summary>
        [XmlArray("CustomCameras")]
        [XmlArrayItem("Camera")]
        public List<PtzCameraProfile> CustomCameras { get; set; } = new List<PtzCameraProfile>();

        public static string ResolveAppDataPath()
        {
            var dir = Path.Combine(
                Environment.GetFolderPath(Environment.SpecialFolder.LocalApplicationData),
                "LibVLCSharpIOT");
            Directory.CreateDirectory(dir);
            return Path.Combine(dir, FileName);
        }

        public static string ResolveProgramPath()
        {
            return Path.Combine(AppDomain.CurrentDomain.BaseDirectory, FileName);
        }

        /// <summary>指定大机 Tab 是否已完成球机确认（各 Tab 独立，互不影响）</summary>
        public bool IsSelectionConfirmed(string tabKey)
        {
            if (string.IsNullOrWhiteSpace(tabKey)) return PtzSelectionConfirmed;
            if (ConfirmedTabs != null &&
                ConfirmedTabs.Any(t => string.Equals(t, tabKey, StringComparison.OrdinalIgnoreCase)))
            {
                return true;
            }
            // 兼容旧版单布尔配置
            return PtzSelectionConfirmed &&
                   (ConfirmedTabs == null || ConfirmedTabs.Count == 0);
        }

        /// <summary>
        /// 只从当前大机 Tab 的设置流媒体候选中筛选可见摄像头：
        /// 未确认显示全部，已确认只显示本 Tab 已勾选球机；撤回后恢复全部。
        /// </summary>
        public List<PtzCameraProfile> SelectVisibleCameras(
            IEnumerable<PtzCameraProfile> allCandidates,
            string tabKey)
        {
            var candidateMap = new Dictionary<string, PtzCameraProfile>(StringComparer.OrdinalIgnoreCase);
            foreach (var c in allCandidates ?? Enumerable.Empty<PtzCameraProfile>())
            {
                if (c == null || string.IsNullOrWhiteSpace(c.Key)) continue;
                if (!string.IsNullOrWhiteSpace(tabKey) &&
                    !string.Equals(c.TabKey, tabKey, StringComparison.OrdinalIgnoreCase)) continue;
                if (!candidateMap.ContainsKey(c.Key)) candidateMap[c.Key] = c;
            }

            Func<PtzCameraProfile, PtzCameraProfile> applyVendor = c =>
            {
                var applied = c.Clone();
                applied.Vendor = GetVendorChoice(c.Key, c.Vendor);
                return applied;
            };

            if (!IsSelectionConfirmed(tabKey))
            {
                return candidateMap.Values.Select(applyVendor).ToList();
            }

            var confirmedKeys = GetConfirmedKeys(tabKey);
            var visible = new List<PtzCameraProfile>();
            var seen = new HashSet<string>(StringComparer.OrdinalIgnoreCase);
            foreach (var confirmed in ConfirmedPtzCameras ?? Enumerable.Empty<PtzCameraProfile>())
            {
                if (confirmed == null || string.IsNullOrWhiteSpace(confirmed.Key) || !seen.Add(confirmed.Key)) continue;
                if (!string.IsNullOrWhiteSpace(tabKey) &&
                    !string.Equals(confirmed.TabKey, tabKey, StringComparison.OrdinalIgnoreCase)) continue;
                PtzCameraProfile source;
                if (!candidateMap.TryGetValue(confirmed.Key, out source)) continue; // 仅保留当前 Tab 设置里存在的设备
                visible.Add(applyVendor(source));
            }
            return visible;
        }

        /// <summary>读取逐台摄像头厂商选择；未配置时使用默认厂商</summary>
        public PtzVendor GetVendorChoice(string cameraKey, PtzVendor defaultVendor = PtzVendor.Dahua)
        {
            if (!string.IsNullOrWhiteSpace(cameraKey) && VendorChoices != null)
            {
                var match = VendorChoices.FirstOrDefault(v => v != null &&
                    string.Equals(v.Key, cameraKey, StringComparison.OrdinalIgnoreCase));
                if (match != null) return match.Vendor;
            }
            return defaultVendor;
        }

        /// <summary>自由指定某台摄像头的大华/海康厂商并持久保存</summary>
        public void SetVendorChoice(string cameraKey, PtzVendor vendor)
        {
            if (string.IsNullOrWhiteSpace(cameraKey)) return;
            if (VendorChoices == null) VendorChoices = new List<PtzVendorChoice>();
            var match = VendorChoices.FirstOrDefault(v => v != null &&
                string.Equals(v.Key, cameraKey, StringComparison.OrdinalIgnoreCase));
            if (match != null) match.Vendor = vendor;
            else VendorChoices.Add(new PtzVendorChoice { Key = cameraKey, Vendor = vendor });

            // 同步已确认球机与授权资料的厂商，保证无缝切换时调用正确的 SDK
            if (ConfirmedPtzCameras != null)
            {
                foreach (var cam in ConfirmedPtzCameras.Where(c => c != null &&
                    string.Equals(c.Key, cameraKey, StringComparison.OrdinalIgnoreCase)))
                {
                    cam.Vendor = vendor;
                }
            }
            var auth = FindAuth(cameraKey);
            if (auth != null) auth.Vendor = vendor;
        }

        /// <summary>指定大机已确认球机的 Key 集合，用于候选列表的勾选状态</summary>
        public HashSet<string> GetConfirmedKeys(string tabKey = null)
        {
            return new HashSet<string>(
                (ConfirmedPtzCameras ?? Enumerable.Empty<PtzCameraProfile>())
                    .Where(c => c != null && !string.IsNullOrWhiteSpace(c.Key) &&
                                (string.IsNullOrWhiteSpace(tabKey) ||
                                 string.Equals(c.TabKey, tabKey, StringComparison.OrdinalIgnoreCase)))
                    .Select(c => c.Key),
                StringComparer.OrdinalIgnoreCase);
        }

        public PtzAuthProfile FindAuth(string cameraKey)
        {
            if (string.IsNullOrWhiteSpace(cameraKey) || AuthProfiles == null) return null;
            return AuthProfiles.FirstOrDefault(a => a != null &&
                string.Equals(a.CameraKey, cameraKey, StringComparison.OrdinalIgnoreCase));
        }

        /// <summary>获取授权信息；没有记录时按摄像头默认资料生成一份未确认的授权</summary>
        public PtzAuthProfile EnsureAuth(PtzCameraProfile camera)
        {
            if (camera == null) return null;
            var auth = FindAuth(camera.Key);
            if (auth != null) return auth;

            auth = new PtzAuthProfile
            {
                CameraKey = camera.Key,
                Vendor = camera.Vendor,
                IPAddress = camera.IPAddress,
                Port = camera.Port,
                UserName = camera.UserName,
                PassWord = camera.PassWord,
                Channel = camera.Channel,
                Confirmed = false
            };
            if (AuthProfiles == null) AuthProfiles = new List<PtzAuthProfile>();
            AuthProfiles.Add(auth);
            return auth;
        }

        public bool IsAuthConfirmed(string cameraKey)
        {
            var auth = FindAuth(cameraKey);
            return auth != null && auth.Confirmed;
        }

        /// <summary>确认指定大机的球机选择：仅影响该 Tab，其他大机配置保持不变</summary>
        public void ConfirmPtzSelection(IEnumerable<PtzCameraProfile> selected, string tabKey)
        {
            if (ConfirmedPtzCameras == null) ConfirmedPtzCameras = new List<PtzCameraProfile>();
            // 先移除该 Tab 的旧确认项，保留其他 Tab 的确认结果
            ConfirmedPtzCameras.RemoveAll(c => c != null &&
                string.Equals(c.TabKey, tabKey, StringComparison.OrdinalIgnoreCase));

            var seen = new HashSet<string>(StringComparer.OrdinalIgnoreCase);
            foreach (var item in selected ?? Enumerable.Empty<PtzCameraProfile>())
            {
                if (item == null || string.IsNullOrWhiteSpace(item.Key) || !seen.Add(item.Key)) continue;
                var cloned = item.Clone();
                cloned.TabKey = tabKey;
                var vendor = GetVendorChoice(cloned.Key, cloned.Vendor);
                cloned.Vendor = vendor;
                SetVendorChoice(cloned.Key, vendor);
                var auth = EnsureAuth(cloned);
                if (auth != null && !auth.Confirmed) auth.Vendor = vendor;
                ConfirmedPtzCameras.Add(cloned);
            }
            if (ConfirmedTabs == null) ConfirmedTabs = new List<string>();
            if (!ConfirmedTabs.Any(t => string.Equals(t, tabKey, StringComparison.OrdinalIgnoreCase)))
            {
                ConfirmedTabs.Add(tabKey);
            }
            PtzSelectionConfirmed = true;
        }

        /// <summary>撤回指定大机的球机选择：仅恢复该 Tab 的全部可选项</summary>
        public void UndoPtzSelection(string tabKey)
        {
            if (ConfirmedTabs != null)
            {
                ConfirmedTabs.RemoveAll(t => string.Equals(t, tabKey, StringComparison.OrdinalIgnoreCase));
            }
            PtzSelectionConfirmed = ConfirmedTabs != null && ConfirmedTabs.Count > 0;
        }

        /// <summary>确认授权信息：持久化并锁定，后续仅允许授权登录</summary>
        public PtzAuthProfile ConfirmAuth(PtzCameraProfile camera, string ip, string port, string userName, string passWord, int channel)
        {
            if (camera == null) return null;
            var auth = EnsureAuth(camera);
            auth.Vendor = camera.Vendor;
            auth.IPAddress = (ip ?? string.Empty).Trim();
            auth.Port = (port ?? string.Empty).Trim();
            auth.UserName = (userName ?? string.Empty).Trim();
            auth.PassWord = passWord ?? string.Empty;
            auth.Channel = channel > 0 ? channel : camera.Channel;
            auth.Confirmed = !string.IsNullOrWhiteSpace(auth.IPAddress) &&
                             !string.IsNullOrWhiteSpace(auth.Port) &&
                             !string.IsNullOrWhiteSpace(auth.UserName);
            return auth;
        }

        /// <summary>反悔授权信息：解除锁定，允许重新填写并重新确认持久化</summary>
        public bool UndoAuth(string cameraKey)
        {
            var auth = FindAuth(cameraKey);
            if (auth == null) return false;
            auth.Confirmed = false;
            return true;
        }

        /// <summary>在当前大机下新增自定义球机并自动加入该 Tab 的已确认列表</summary>
        public PtzCameraProfile AddCustomCamera(PtzVendor vendor, string name, string ip, string port,
            string userName, string passWord, int channel, string tabKey, string streamUrl = null)
        {
            var profile = new PtzCameraProfile
            {
                Name = string.IsNullOrWhiteSpace(name) ? "自定义球机" : name.Trim(),
                TabKey = tabKey,
                StreamUrl = streamUrl ?? string.Empty,
                Vendor = vendor,
                IPAddress = (ip ?? string.Empty).Trim(),
                Port = (port ?? string.Empty).Trim(),
                UserName = (userName ?? string.Empty).Trim(),
                PassWord = passWord ?? string.Empty,
                Channel = Math.Max(1, channel),
                MachineNo = tabKey,
                Source = "Custom"
            };
            profile.Key = PtzCameraProfile.BuildKey(profile.TabKey, profile.Name);

            if (CustomCameras == null) CustomCameras = new List<PtzCameraProfile>();
            CustomCameras.RemoveAll(c => c != null &&
                string.Equals(c.Key, profile.Key, StringComparison.OrdinalIgnoreCase));
            CustomCameras.Add(profile.Clone());

            var otherTabs = ConfirmedPtzCameras == null
                ? new List<PtzCameraProfile>()
                : ConfirmedPtzCameras.Where(c => c != null &&
                    !string.Equals(c.TabKey, tabKey, StringComparison.OrdinalIgnoreCase)).ToList();
            otherTabs.Add(profile.Clone());
            ConfirmedPtzCameras = otherTabs;

            if (ConfirmedTabs == null) ConfirmedTabs = new List<string>();
            if (!ConfirmedTabs.Any(t => string.Equals(t, tabKey, StringComparison.OrdinalIgnoreCase)))
            {
                ConfirmedTabs.Add(tabKey);
            }
            PtzSelectionConfirmed = true;

            SetVendorChoice(profile.Key, vendor);
            ConfirmAuth(profile, profile.IPAddress, profile.Port, profile.UserName, profile.PassWord, profile.Channel);
            return profile;
        }

        public void RemoveCustomCamera(string key)
        {
            if (string.IsNullOrWhiteSpace(key)) return;
            if (CustomCameras != null)
            {
                var item = CustomCameras.FirstOrDefault(c => string.Equals(c.Key, key, StringComparison.OrdinalIgnoreCase));
                if (item != null) CustomCameras.Remove(item);
            }
            if (ConfirmedPtzCameras != null)
            {
                var confirmed = ConfirmedPtzCameras.FirstOrDefault(c => string.Equals(c.Key, key, StringComparison.OrdinalIgnoreCase));
                if (confirmed != null) ConfirmedPtzCameras.Remove(confirmed);
            }
            var auth = FindAuth(key);
            if (auth != null && AuthProfiles != null) AuthProfiles.Remove(auth);
            if (VendorChoices != null)
            {
                var choice = VendorChoices.FirstOrDefault(v => v != null &&
                    string.Equals(v.Key, key, StringComparison.OrdinalIgnoreCase));
                if (choice != null) VendorChoices.Remove(choice);
            }
        }

        public void Normalize()
        {
            if (ConfirmedPtzCameras == null) ConfirmedPtzCameras = new List<PtzCameraProfile>();
            if (AuthProfiles == null) AuthProfiles = new List<PtzAuthProfile>();
            if (CustomCameras == null) CustomCameras = new List<PtzCameraProfile>();
            if (VendorChoices == null) VendorChoices = new List<PtzVendorChoice>();
            if (ConfirmedTabs == null) ConfirmedTabs = new List<string>();
            // 兼容旧版单布尔配置迁移到按 Tab 独立确认
            if (PtzSelectionConfirmed && ConfirmedTabs.Count == 0 && ConfirmedPtzCameras.Count > 0)
            {
                foreach (var tab in ConfirmedPtzCameras.Where(c => c != null && !string.IsNullOrWhiteSpace(c.TabKey))
                    .Select(c => c.TabKey).Distinct(StringComparer.OrdinalIgnoreCase))
                {
                    ConfirmedTabs.Add(tab);
                }
            }
            PtzSelectionConfirmed = ConfirmedTabs.Count > 0;
        }

        public PtzPlatformSettings Clone()
        {
            var path = Path.Combine(Path.GetTempPath(), "ptz_settings_clone_" + Guid.NewGuid().ToString("N") + ".xml");
            try
            {
                Save(path);
                return Load(path);
            }
            finally
            {
                try { if (File.Exists(path)) File.Delete(path); } catch { }
            }
        }

        public static PtzPlatformSettings Load()
        {
            var appDataPath = ResolveAppDataPath();
            var programPath = ResolveProgramPath();
            string chosen = null;
            DateTime chosenTime = DateTime.MinValue;
            foreach (var candidate in new[] { appDataPath, programPath })
            {
                try
                {
                    if (!File.Exists(candidate)) continue;
                    var stamp = File.GetLastWriteTimeUtc(candidate);
                    if (stamp > chosenTime)
                    {
                        chosenTime = stamp;
                        chosen = candidate;
                    }
                }
                catch { }
            }

            if (chosen == null)
            {
                var settings = new PtzPlatformSettings();
                try { settings.Save(appDataPath); } catch { }
                try { settings.Save(programPath); } catch { }
                return settings;
            }

            var loaded = Load(chosen);
            try
            {
                if (!File.Exists(appDataPath)) loaded.Save(appDataPath);
            }
            catch { }
            return loaded;
        }

        public static PtzPlatformSettings Load(string path)
        {
            var settings = new PtzPlatformSettings();
            try
            {
                if (!File.Exists(path))
                {
                    settings.Save(path);
                    return settings;
                }
                var serializer = new XmlSerializer(typeof(PtzPlatformSettings));
                using (var reader = new StreamReader(path))
                {
                    var loaded = serializer.Deserialize(reader) as PtzPlatformSettings;
                    if (loaded != null) settings = loaded;
                }
            }
            catch (Exception)
            {
                // 配置损坏时不阻塞中控平台打开，回退空配置并重写
                settings = new PtzPlatformSettings();
                try { settings.Save(path); } catch { }
            }
            settings.Normalize();
            return settings;
        }

        public void Save()
        {
            Exception lastError = null;
            foreach (var path in new[] { ResolveAppDataPath(), ResolveProgramPath() })
            {
                try { Save(path); }
                catch (Exception ex) { lastError = ex; }
            }
            if (lastError != null && !File.Exists(ResolveAppDataPath()))
            {
                throw lastError;
            }
        }

        public void Save(string path)
        {
            Normalize();
            var serializer = new XmlSerializer(typeof(PtzPlatformSettings));
            var dir = Path.GetDirectoryName(path);
            if (!string.IsNullOrEmpty(dir) && !Directory.Exists(dir)) Directory.CreateDirectory(dir);
            var temp = path + ".tmp";
            using (var writer = new StreamWriter(temp, false, new System.Text.UTF8Encoding(false)))
            {
                serializer.Serialize(writer, this);
            }
            File.Copy(temp, path, true);
            File.Delete(temp);
        }
    }
}
