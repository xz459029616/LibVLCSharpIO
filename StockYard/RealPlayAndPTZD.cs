using System;
using System.Collections.Generic;
using System.Linq;
using System.Windows.Forms;
using LibVLCSharpLg.common;

namespace LibVLCSharpLg
{
    /// <summary>
    /// 中控平台：逐台自由指定大华/海康厂商、多选球机并持久化；
    /// 确认后未选摄像头不再出现，撤回可恢复全部；不同厂商球机无缝切换预览与云台方向控制。
    /// </summary>
    public partial class RealPlayAndPTZD : Form
    {
        public string RedisValue { get; set; }
        public int machineNo { get; set; }
        public CameraSchedulerService SchedulerService { get; set; }
        public VideoSettings VideoSettings { get; set; }
        public PtzPlatformSettings PtzSettings { get; set; }
        public string CurrentTabKey { get; set; }
        public double PositionMeters { get; set; } = -1;

        private PtzPlatformSettings _settings;
        private List<PtzCameraProfile> _allCandidates = new List<PtzCameraProfile>();
        private List<PtzCameraProfile> _visibleCameras = new List<PtzCameraProfile>();
        private IPtzCameraController _controller;
        private PtzCameraProfile _currentCamera;
        private PtzAuthProfile _currentAuth;
        private bool _suppressSelectionChanged;
        private bool _previewRunning;
        private string _autoLoginError;
        private PtzAction? _activePtzAction;
        private int SpeedValue = 4;
        private const int MinSpeed = 1;
        private const int MaxSpeed = 8;

        public RealPlayAndPTZD()
        {
            InitializeComponent();
            this.TopMost = true;
            this.Load += new EventHandler(RealPlayAndPTZ_Load);
            // 鼠标移出按钮时也要发送停止命令，防止球机一直转动不停
            var ptzButtons = new[]
            {
                new { Btn = topleft_button, Action = PtzAction.UpLeft },
                new { Btn = top_button, Action = PtzAction.Up },
                new { Btn = topright_button, Action = PtzAction.UpRight },
                new { Btn = left_button, Action = PtzAction.Left },
                new { Btn = right_button, Action = PtzAction.Right },
                new { Btn = bottomleft_button, Action = PtzAction.DownLeft },
                new { Btn = bottom_button, Action = PtzAction.Down },
                new { Btn = bottomright_button, Action = PtzAction.DownRight },
                new { Btn = zoomadd_button, Action = PtzAction.ZoomIn },
                new { Btn = zoomdec_button, Action = PtzAction.ZoomOut },
                new { Btn = focusadd_button, Action = PtzAction.FocusNear },
                new { Btn = focusdec_button, Action = PtzAction.FocusFar },
                new { Btn = apertureadd_button, Action = PtzAction.IrisOpen },
                new { Btn = aperturedec_button, Action = PtzAction.IrisClose }
            };
            foreach (var entry in ptzButtons)
            {
                var action = entry.Action;
                entry.Btn.MouseLeave += (s, e) => SendPtz(action, true);
            }
        }

        private void RealPlayAndPTZ_Load(object sender, EventArgs e)
        {
            try
            {
                streamtype_comboBox.SelectedIndex = 0;
                newCameraVendor_comboBox.SelectedIndex = 0;
                RefreshFromSettings(VideoSettings, PtzSettings, CurrentTabKey, PositionMeters);
            }
            catch (Exception ex)
            {
                MessageBox.Show(this, "中控平台加载配置失败：" + ex.Message, "中控平台");
            }
        }

        /// <summary>
        /// 从设置与当前大机 Tab 重新加载全部候选设备；切换大机后点击中控平台会调用此方法，
        /// 保证只带出当前大机对应的流媒体设备，且不依赖任何硬编码清单。
        /// </summary>
        private void help_button_Click(object sender, EventArgs e)
        {
            try
            {
                OperationHelp.Show("ptz");
            }
            catch (Exception ex)
            {
                MessageBox.Show("打开操作说明失败: " + ex.Message, "错误", MessageBoxButtons.OK, MessageBoxIcon.Error);
            }
        }

        public void RefreshFromSettings(VideoSettings videoSettings, PtzPlatformSettings ptzSettings,
            string tabKey, double positionMeters)
        {
            if (videoSettings != null) VideoSettings = videoSettings;
            if (VideoSettings == null) VideoSettings = VideoSettings.Load();
            _settings = ptzSettings ?? PtzSettings ?? PtzPlatformSettings.Load();
            PtzSettings = _settings;
            CurrentTabKey = tabKey;
            PositionMeters = positionMeters;

            var resolvedTab = ResolveTabKey();
            var tab = VideoSettings.FindTab(resolvedTab);
            label16.Text = tab != null ? (tab.Header ?? tab.Key) : string.Empty;
            this.Text = "涟钢球机云管理平台" +
                        (string.IsNullOrWhiteSpace(label16.Text) ? string.Empty : "(" + label16.Text + ")");

            RebuildCandidates();
            RefreshCameraLists();
        }

        private string ResolveTabKey()
        {
            if (!string.IsNullOrWhiteSpace(CurrentTabKey) && VideoSettings != null &&
                VideoSettings.FindTab(CurrentTabKey) != null)
            {
                return CurrentTabKey;
            }
            return VideoSettings != null ? VideoSettings.DefaultTab : null;
        }

        private double ResolvePositionMeters()
        {
            if (PositionMeters >= 0) return PositionMeters;
            return SchedulerService != null ? SchedulerService.LastPositionMeters : -1;
        }

        private void RebuildCandidates()
        {
            _allCandidates = PtzCameraCatalog.BuildFromSettings(
                VideoSettings, _settings, ResolveTabKey(), ResolvePositionMeters());
        }

        private static string VendorText(PtzVendor vendor)
        {
            return vendor == PtzVendor.Hikvision ? "海康威视" : "大华";
        }

        private static PtzVendor ParseVendorText(object value)
        {
            return value != null && value.ToString().Contains("海康")
                ? PtzVendor.Hikvision
                : PtzVendor.Dahua;
        }

        private static string SourceText(string source)
        {
            if (string.IsNullOrWhiteSpace(source)) return "基础";
            if (source.StartsWith("Machine", StringComparison.OrdinalIgnoreCase)) return "大机固定";
            if (source.Equals("Scheduler", StringComparison.OrdinalIgnoreCase)) return "区域调度";
            if (source.Equals("Dynamic", StringComparison.OrdinalIgnoreCase)) return "动态球机";
            if (source.Equals("Custom", StringComparison.OrdinalIgnoreCase)) return "自定义";
            return source;
        }

        /// <summary>按确认状态刷新下拉框与多选厂商配置表</summary>
        private void RefreshCameraLists()
        {
            _suppressSelectionChanged = true;
            try
            {
                var tabKey = ResolveTabKey();
                _visibleCameras = _settings.SelectVisibleCameras(_allCandidates, tabKey);
                var confirmedKeys = _settings.GetConfirmedKeys(tabKey);

                camera_comboBox.BeginUpdate();
                try
                {
                    camera_comboBox.Items.Clear();
                    dgvPtzCameras.Rows.Clear();
                    foreach (var cam in _visibleCameras)
                    {
                        camera_comboBox.Items.Add(cam.DisplayName);
                        var checkedState = _settings.IsSelectionConfirmed(tabKey) || confirmedKeys.Contains(cam.Key);
                        var index = dgvPtzCameras.Rows.Add(
                            checkedState, cam.Name, cam.Channel,
                            VendorText(cam.Vendor), cam.StreamUrl, SourceText(cam.Source));
                        if (index >= 0)
                        {
                            dgvPtzCameras.Rows[index].Cells["colSelect"].Value = checkedState;
                            dgvPtzCameras.Rows[index].Cells["colVendor"].Value = VendorText(cam.Vendor);
                        }
                    }
                    if (camera_comboBox.Items.Count > 0)
                    {
                        camera_comboBox.SelectedIndex = 0;
                    }
                }
                finally
                {
                    camera_comboBox.EndUpdate();
                }
                undoPtz_button.Enabled = _settings.IsSelectionConfirmed(tabKey);
            }
            finally
            {
                _suppressSelectionChanged = false;
            }

            ApplyCameraSelection(camera_comboBox.SelectedIndex);
        }

        private void camera_comboBox_SelectedIndexChanged(object sender, EventArgs e)
        {
            if (_suppressSelectionChanged) return;
            ApplyCameraSelection(camera_comboBox.SelectedIndex);
        }

        private void dgvPtzCameras_CurrentCellDirtyStateChanged(object sender, EventArgs e)
        {
            if (_suppressSelectionChanged) return;
            if (dgvPtzCameras.IsCurrentCellDirty &&
                dgvPtzCameras.CurrentCell != null &&
                dgvPtzCameras.CurrentCell.ColumnIndex == dgvPtzCameras.Columns["colVendor"].Index)
            {
                dgvPtzCameras.CommitEdit(DataGridViewDataErrorContexts.Commit);
            }
        }

        private void dgvPtzCameras_CellValueChanged(object sender, DataGridViewCellEventArgs e)
        {
            if (_suppressSelectionChanged || e == null || e.RowIndex < 0) return;
            if (e.RowIndex >= _visibleCameras.Count) return;

            var cam = _visibleCameras[e.RowIndex];
            if (e.ColumnIndex == dgvPtzCameras.Columns["colVendor"].Index)
            {
                var vendor = ParseVendorText(dgvPtzCameras.Rows[e.RowIndex].Cells["colVendor"].Value);
                cam.Vendor = vendor;
                _settings.SetVendorChoice(cam.Key, vendor);
                _settings.Save();

                // 同步下拉框名称中的厂商标记；若正在操作此摄像头则无缝重建对应厂商控制器
                _suppressSelectionChanged = true;
                try
                {
                    camera_comboBox.Items[e.RowIndex] = cam.DisplayName;
                }
                finally { _suppressSelectionChanged = false; }

                if (_currentCamera != null &&
                    string.Equals(_currentCamera.Key, cam.Key, StringComparison.OrdinalIgnoreCase))
                {
                    ApplyCameraSelection(e.RowIndex);
                }
                UpdateStatusLabel();
            }
            else if (e.ColumnIndex == dgvPtzCameras.Columns["colSelect"].Index)
            {
                var selected = dgvPtzCameras.Rows[e.RowIndex].Cells["colSelect"].Value;
                if (selected is bool && (bool)selected)
                {
                    camera_comboBox.SelectedIndex = e.RowIndex;
                }
            }
        }

        private void ApplyCameraSelection(int index)
        {
            var wasPreviewRunning = _previewRunning;
            LogoutCurrent();
            _autoLoginError = null;

            if (index < 0 || index >= _visibleCameras.Count)
            {
                _currentCamera = null;
                _currentAuth = null;
                _previewRunning = false;
                ClearAuthFields();
                InitOrLogoutUI();
                UpdateAuthUI();
                UpdateStatusLabel();
                return;
            }

            _currentCamera = _visibleCameras[index];
            _currentAuth = _settings.EnsureAuth(_currentCamera);
            if (_currentAuth != null && !_currentAuth.Confirmed)
            {
                _currentAuth.Vendor = _currentCamera.Vendor;
            }

            _suppressSelectionChanged = true;
            try
            {
                ip_textBox.Text = _currentAuth.IPAddress;
                port_textBox.Text = _currentAuth.Port;
                name_textBox.Text = _currentAuth.UserName;
                pwd_textBox.Text = _currentAuth.PassWord;
                label17.Text = (_currentAuth.Channel > 0 ? _currentAuth.Channel : _currentCamera.Channel).ToString();
                newCameraVendor_comboBox.SelectedIndex = (int)_currentCamera.Vendor;
                if (dgvPtzCameras.CurrentRow != null && dgvPtzCameras.CurrentRow.Index != index &&
                    index < dgvPtzCameras.Rows.Count)
                {
                    dgvPtzCameras.CurrentCell = dgvPtzCameras.Rows[index].Cells["colName"];
                }
            }
            finally
            {
                _suppressSelectionChanged = false;
            }

            InitOrLogoutUI();
            UpdateAuthUI();
            UpdateStatusLabel();
            TryAutoLogin(wasPreviewRunning);
        }

        private void ClearAuthFields()
        {
            ip_textBox.Text = string.Empty;
            port_textBox.Text = string.Empty;
            name_textBox.Text = string.Empty;
            pwd_textBox.Text = string.Empty;
            label17.Text = "1";
        }

        /// <summary>授权信息确认后锁定文本框，只允许授权登录；撤回后解锁可重新填写</summary>
        private void UpdateAuthUI()
        {
            var hasCamera = _currentCamera != null && _currentAuth != null;
            var locked = hasCamera && _currentAuth.Confirmed;
            ip_textBox.Enabled = hasCamera && !locked;
            port_textBox.Enabled = hasCamera && !locked;
            name_textBox.Enabled = hasCamera && !locked;
            pwd_textBox.Enabled = hasCamera && !locked;
            confirmAuth_button.Enabled = hasCamera && !locked;
            undoAuth_button.Enabled = locked;
            login_button.Enabled = hasCamera;
            removeCamera_button.Enabled = hasCamera &&
                string.Equals(_currentCamera.Source, "Custom", StringComparison.OrdinalIgnoreCase);
        }

        private void UpdateStatusLabel()
        {
            var lines = new List<string>();
            var tabKey = ResolveTabKey();
            var tab = VideoSettings != null ? VideoSettings.FindTab(tabKey) : null;
            lines.Add("当前大机：" + (tab != null ? tab.Header : tabKey) +
                      "，设置流媒体 " + _allCandidates.Count + " 台，显示 " + _visibleCameras.Count +
                      " 台（" + (_settings.IsSelectionConfirmed(tabKey) ? "仅已确认球机" : "全部待选") + "）");
            if (_currentCamera != null)
            {
                lines.Add("当前：" + _currentCamera.DisplayName + "，通道 " + label17.Text);
                if (!string.IsNullOrWhiteSpace(_autoLoginError))
                {
                    lines.Add("自动切换失败：" + _autoLoginError);
                }
                else if (_currentAuth != null && _currentAuth.Confirmed)
                {
                    lines.Add("授权已锁定，可无缝切换预览与云台；如需修改点“撤回授权”。");
                }
                else
                {
                    lines.Add("授权未确认：填写 IP/端口/账号/密码后点“确认授权信息”。");
                }
            }
            else
            {
                lines.Add("请勾选球机并逐台指定厂商后点击“确认球机”，或新增球机。");
            }
            ptzStatus_label.Text = string.Join("  |  ", lines);
        }

        private void port_textBox_KeyPress(object sender, KeyPressEventArgs e)
        {
            if (e.KeyChar != 8 && !char.IsDigit(e.KeyChar)) e.Handled = true;
        }

        #region 球机多选、逐台厂商与撤回重选

        private void confirmPtz_button_Click(object sender, EventArgs e)
        {
            var selected = new List<PtzCameraProfile>();
            for (int i = 0; i < dgvPtzCameras.Rows.Count && i < _visibleCameras.Count; i++)
            {
                var cell = dgvPtzCameras.Rows[i].Cells["colSelect"].Value;
                if (!(cell is bool) || !(bool)cell) continue;

                var copy = _visibleCameras[i].Clone();
                copy.Vendor = ParseVendorText(dgvPtzCameras.Rows[i].Cells["colVendor"].Value);
                _settings.SetVendorChoice(copy.Key, copy.Vendor);
                selected.Add(copy);
            }

            if (selected.Count == 0)
            {
                MessageBox.Show(this, "请至少勾选一个球机后再确认。", "中控平台");
                return;
            }

            _settings.ConfirmPtzSelection(selected, ResolveTabKey());
            _settings.Save();
            RefreshCameraLists();

            var hikCount = selected.Count(c => c.Vendor == PtzVendor.Hikvision);
            MessageBox.Show(this,
                string.Format("已确认 {0} 个球机（大华 {1} 台、海康 {2} 台）并持久化；未选摄像头将不再显示，点击“撤回重选”可恢复。",
                    selected.Count, selected.Count - hikCount, hikCount),
                "中控平台");
        }

        private void undoPtz_button_Click(object sender, EventArgs e)
        {
            _settings.UndoPtzSelection(ResolveTabKey());
            _settings.Save();
            RebuildCandidates();
            RefreshCameraLists();
            MessageBox.Show(this,
                "已撤回球机确认，恢复全部摄像头可选项；上次勾选与逐台厂商配置仍保留，可自由调整后重新确认。",
                "中控平台");
        }

        private void confirmAuth_button_Click(object sender, EventArgs e)
        {
            if (_currentCamera == null)
            {
                MessageBox.Show(this, "请先选择摄像头。", "中控平台");
                return;
            }

            var ip = ip_textBox.Text.Trim();
            var port = port_textBox.Text.Trim();
            var user = name_textBox.Text.Trim();
            ushort portValue;
            int channel;
            if (string.IsNullOrWhiteSpace(ip) || string.IsNullOrWhiteSpace(port) || string.IsNullOrWhiteSpace(user))
            {
                MessageBox.Show(this, "请完整填写设备 IP、端口和用户账号。", "中控平台");
                return;
            }
            if (!ushort.TryParse(port, out portValue))
            {
                MessageBox.Show(this, "端口必须为 1-65535 的数字。", "中控平台");
                return;
            }
            if (!int.TryParse(label17.Text.Trim(), out channel) || channel < 1 || channel > 255)
            {
                MessageBox.Show(this, "通道号无效，请填写 1-255 的整数。", "中控平台");
                return;
            }

            var vendor = _currentCamera.Vendor;
            _settings.SetVendorChoice(_currentCamera.Key, vendor);
            var auth = _settings.ConfirmAuth(_currentCamera, ip, port, user, pwd_textBox.Text, channel);
            auth.Vendor = vendor;
            _settings.Save();

            UpdateAuthUI();
            TryAutoLogin(false);
            UpdateStatusLabel();
            MessageBox.Show(this,
                "授权信息已确认并持久化（厂商：" + VendorText(vendor) +
                "），后续可直接无缝切换。如需修改请点击“撤回授权”。",
                "中控平台");
        }

        private void undoAuth_button_Click(object sender, EventArgs e)
        {
            if (_currentCamera == null) return;
            LogoutCurrent();
            _previewRunning = false;
            _settings.UndoAuth(_currentCamera.Key);
            _settings.Save();
            InitOrLogoutUI();
            UpdateAuthUI();
            UpdateStatusLabel();
            MessageBox.Show(this, "已撤回授权信息，现在可以重新填写 IP/端口/账号/密码并再次确认。", "中控平台");
        }

        private void addCamera_button_Click(object sender, EventArgs e)
        {
            var ip = ip_textBox.Text.Trim();
            var port = port_textBox.Text.Trim();
            var user = name_textBox.Text.Trim();
            ushort portValue;
            int channel;
            if (string.IsNullOrWhiteSpace(ip) || !ushort.TryParse(port, out portValue) ||
                string.IsNullOrWhiteSpace(user) ||
                !int.TryParse(label17.Text.Trim(), out channel) || channel < 1 || channel > 255)
            {
                MessageBox.Show(this,
                    "请先在上方填写完整的设备 IP、端口、用户账号与通道号，再点击“新增球机”。",
                    "中控平台");
                return;
            }

            var vendor = ParseVendorText(newCameraVendor_comboBox.SelectedItem);
            var currentRowName = dgvPtzCameras.CurrentRow != null &&
                                 dgvPtzCameras.CurrentRow.Cells["colName"].Value != null
                ? dgvPtzCameras.CurrentRow.Cells["colName"].Value.ToString().Trim()
                : string.Empty;
            var name = string.IsNullOrWhiteSpace(currentRowName)
                ? "自定义" + VendorText(vendor) + "球机 " + ip
                : currentRowName;

            var created = _settings.AddCustomCamera(vendor, name, ip, port, user, pwd_textBox.Text,
                channel, ResolveTabKey(), _currentCamera != null ? _currentCamera.StreamUrl : null);
            _settings.Save();
            RebuildCandidates();
            RefreshCameraLists();

            for (int i = 0; i < _visibleCameras.Count; i++)
            {
                if (string.Equals(_visibleCameras[i].Key, created.Key, StringComparison.OrdinalIgnoreCase))
                {
                    camera_comboBox.SelectedIndex = i;
                    break;
                }
            }
            MessageBox.Show(this, "已新增 " + created.VendorName + " 球机并持久化。", "中控平台");
        }

        private void removeCamera_button_Click(object sender, EventArgs e)
        {
            if (_currentCamera == null ||
                !string.Equals(_currentCamera.Source, "Custom", StringComparison.OrdinalIgnoreCase))
            {
                return;
            }
            if (MessageBox.Show(this, "确认删除自定义球机「" + _currentCamera.Name + "」？", "中控平台",
                MessageBoxButtons.YesNo) != DialogResult.Yes) return;

            LogoutCurrent();
            _previewRunning = false;
            _settings.RemoveCustomCamera(_currentCamera.Key);
            _settings.Save();
            RebuildCandidates();
            RefreshCameraLists();
        }

        #endregion

        #region 无缝切换登录、预览与统一云台控制

        /// <summary>按当前摄像头厂商自动创建/销毁控制器并登录，实现海康/大华无缝切换</summary>
        private void TryAutoLogin(bool keepPreview)
        {
            if (_currentCamera == null || _currentAuth == null || !_currentAuth.Confirmed)
            {
                UpdateStatusLabel();
                return;
            }

            _autoLoginError = null;
            var controller = PtzControllerFactory.Create(_currentAuth.Vendor);
            if (!controller.Login(_currentAuth))
            {
                _autoLoginError = controller.LastError;
                controller.Dispose();
                InitOrLogoutUI();
                UpdateStatusLabel();
                return;
            }

            _controller = controller;
            LoginUI();
            if (keepPreview && StartPreviewInternal())
            {
                start_realplay_button.Text = "停止预览";
                streamtype_comboBox.Enabled = false;
                _previewRunning = true;
            }
            else
            {
                _previewRunning = false;
            }
            UpdateStatusLabel();
        }

        private bool StartPreviewInternal()
        {
            if (_controller == null || !_controller.IsLoggedIn || _currentAuth == null) return false;
            try
            {
                return _controller.StartPreview(realplay_pictureBox.Handle, _currentAuth,
                    streamtype_comboBox.SelectedIndex);
            }
            catch (Exception ex)
            {
                _autoLoginError = "预览异常：" + ex.Message;
                return false;
            }
        }

        private void login_button_Click(object sender, EventArgs e)
        {
            if (_controller != null && _controller.IsLoggedIn)
            {
                LogoutCurrent();
                _previewRunning = false;
                InitOrLogoutUI();
                UpdateStatusLabel();
                return;
            }
            if (_currentCamera == null || _currentAuth == null)
            {
                MessageBox.Show(this, "请先选择摄像头。", "中控平台");
                return;
            }
            if (!_currentAuth.Confirmed)
            {
                MessageBox.Show(this,
                    "请先填写授权信息并点击“确认授权信息”，确认后方可授权登录。",
                    "中控平台");
                return;
            }

            TryAutoLogin(false);
            if (!string.IsNullOrWhiteSpace(_autoLoginError))
            {
                MessageBox.Show(this, "授权登录失败：" + _autoLoginError, "中控平台");
            }
        }

        private void LogoutCurrent()
        {
            _previewRunning = false;
            // 切换球机或关闭窗口前若正按住方向键，先发送停止命令，避免摄像头持续旋转
            StopActivePtz();
            if (_controller == null) return;
            try { _controller.Dispose(); } catch { }
            _controller = null;
        }

        private void start_realplay_button_Click(object sender, EventArgs e)
        {
            if (_controller == null || !_controller.IsLoggedIn)
            {
                MessageBox.Show(this, "请先授权登录。", "中控平台");
                return;
            }

            try
            {
                if (start_realplay_button.Text == "开始预览")
                {
                    if (!StartPreviewInternal())
                    {
                        MessageBox.Show(this, "预览失败：" + (_controller.LastError ?? _autoLoginError), "中控平台");
                        return;
                    }
                    start_realplay_button.Text = "停止预览";
                    streamtype_comboBox.Enabled = false;
                    _previewRunning = true;
                }
                else
                {
                    _controller.StopPreview();
                    start_realplay_button.Text = "开始预览";
                    streamtype_comboBox.Enabled = true;
                    _previewRunning = false;
                    realplay_pictureBox.Refresh();
                }
            }
            catch (Exception ex)
            {
                MessageBox.Show(this, "预览操作异常：" + ex.Message, "中控平台");
            }
        }

        private void step_comboBox_SelectedIndexChanged(object sender, EventArgs e)
        {
            SpeedValue = PtzCommandMapper.NormalizeSpeed(step_comboBox.SelectedIndex + 1);
        }

        private void StopActivePtz()
        {
            var active = _activePtzAction;
            _activePtzAction = null;
            if (active.HasValue) SendPtz(active.Value, true);
        }

        private void SendPtz(PtzAction action, bool stop)
        {
            try
            {
                if (stop)
                {
                    if (_activePtzAction == action) _activePtzAction = null;
                }
                else
                {
                    _activePtzAction = action;
                }
                if (_controller == null || !_controller.IsLoggedIn || _currentAuth == null) return;
                var ok = _controller.SendPtz(action, _currentAuth, SpeedValue, stop);
                if (!ok && !stop)
                {
                    MessageBox.Show(this, "云台控制失败：" + _controller.LastError, "中控平台");
                }
            }
            catch (Exception ex)
            {
                if (!stop) MessageBox.Show(this, "云台控制异常：" + ex.Message, "中控平台");
            }
        }

        private void topleft_button_MouseDown(object sender, MouseEventArgs e) { SendPtz(PtzAction.UpLeft, false); }
        private void topleft_button_MouseUp(object sender, MouseEventArgs e) { SendPtz(PtzAction.UpLeft, true); }
        private void top_button_MouseDown(object sender, MouseEventArgs e) { SendPtz(PtzAction.Up, false); }
        private void top_button_MouseUp(object sender, MouseEventArgs e) { SendPtz(PtzAction.Up, true); }
        private void topright_button_MouseDown(object sender, MouseEventArgs e) { SendPtz(PtzAction.UpRight, false); }
        private void topright_button_MouseUp(object sender, MouseEventArgs e) { SendPtz(PtzAction.UpRight, true); }
        private void left_button_MouseDown(object sender, MouseEventArgs e) { SendPtz(PtzAction.Left, false); }
        private void left_button_MouseUp(object sender, MouseEventArgs e) { SendPtz(PtzAction.Left, true); }
        private void right_button_MouseDown(object sender, MouseEventArgs e) { SendPtz(PtzAction.Right, false); }
        private void right_button_MouseUp(object sender, MouseEventArgs e) { SendPtz(PtzAction.Right, true); }
        private void bottomleft_button_MouseDown(object sender, MouseEventArgs e) { SendPtz(PtzAction.DownLeft, false); }
        private void bottomleft_button_MouseUp(object sender, MouseEventArgs e) { SendPtz(PtzAction.DownLeft, true); }
        private void bottom_button_MouseDown(object sender, MouseEventArgs e) { SendPtz(PtzAction.Down, false); }
        private void bottom_button_MouseUp(object sender, MouseEventArgs e) { SendPtz(PtzAction.Down, true); }
        private void bottomright_button_MouseDown(object sender, MouseEventArgs e) { SendPtz(PtzAction.DownRight, false); }
        private void bottomright_button_MouseUp(object sender, MouseEventArgs e) { SendPtz(PtzAction.DownRight, true); }
        private void zoomadd_button_MouseDown(object sender, MouseEventArgs e) { SendPtz(PtzAction.ZoomIn, false); }
        private void zoomadd_button_MouseUp(object sender, MouseEventArgs e) { SendPtz(PtzAction.ZoomIn, true); }
        private void zoomdec_button_MouseDown(object sender, MouseEventArgs e) { SendPtz(PtzAction.ZoomOut, false); }
        private void zoomdec_button_MouseUp(object sender, MouseEventArgs e) { SendPtz(PtzAction.ZoomOut, true); }
        private void focusadd_button_MouseDown(object sender, MouseEventArgs e) { SendPtz(PtzAction.FocusNear, false); }
        private void focusadd_button_MouseUp(object sender, MouseEventArgs e) { SendPtz(PtzAction.FocusNear, true); }
        private void focusdec_button_MouseDown(object sender, MouseEventArgs e) { SendPtz(PtzAction.FocusFar, false); }
        private void focusdec_button_MouseUp(object sender, MouseEventArgs e) { SendPtz(PtzAction.FocusFar, true); }
        private void apertureadd_button_MouseDown(object sender, MouseEventArgs e) { SendPtz(PtzAction.IrisOpen, false); }
        private void apertureadd_button_MouseUp(object sender, MouseEventArgs e) { SendPtz(PtzAction.IrisOpen, true); }
        private void aperturedec_button_MouseDown(object sender, MouseEventArgs e) { SendPtz(PtzAction.IrisClose, false); }
        private void aperturedec_button_MouseUp(object sender, MouseEventArgs e) { SendPtz(PtzAction.IrisClose, true); }

        #endregion

        #region UI 状态切换

        private void InitOrLogoutUI()
        {
            step_comboBox.Enabled = false;
            login_button.Text = "授权登录";
            streamtype_comboBox.Enabled = false;
            start_realplay_button.Enabled = false;
            start_realplay_button.Text = "开始预览";
            topleft_button.Enabled = false;
            topright_button.Enabled = false;
            top_button.Enabled = false;
            left_button.Enabled = false;
            right_button.Enabled = false;
            bottom_button.Enabled = false;
            bottomleft_button.Enabled = false;
            bottomright_button.Enabled = false;
            zoomadd_button.Enabled = false;
            zoomdec_button.Enabled = false;
            focusadd_button.Enabled = false;
            focusdec_button.Enabled = false;
            apertureadd_button.Enabled = false;
            aperturedec_button.Enabled = false;
            realplay_pictureBox.Refresh();
        }

        private void LoginUI()
        {
            step_comboBox.Items.Clear();
            for (int i = MinSpeed; i <= MaxSpeed; i++) step_comboBox.Items.Add(i);
            if (step_comboBox.Items.Count > 0)
            {
                step_comboBox.SelectedIndex = Math.Max(0, Math.Min(MaxSpeed - 1, SpeedValue - 1));
            }
            step_comboBox.Enabled = true;
            login_button.Text = "登出";
            streamtype_comboBox.Enabled = true;
            if (streamtype_comboBox.SelectedIndex < 0) streamtype_comboBox.SelectedIndex = 0;
            start_realplay_button.Enabled = true;
            topleft_button.Enabled = true;
            topright_button.Enabled = true;
            top_button.Enabled = true;
            left_button.Enabled = true;
            right_button.Enabled = true;
            bottom_button.Enabled = true;
            bottomleft_button.Enabled = true;
            bottomright_button.Enabled = true;
            zoomadd_button.Enabled = true;
            zoomdec_button.Enabled = true;
            focusadd_button.Enabled = true;
            focusdec_button.Enabled = true;
            apertureadd_button.Enabled = true;
            aperturedec_button.Enabled = true;
        }

        #endregion

        private void RealPlayAndPTZD_FormClosing(object sender, FormClosingEventArgs e)
        {
            LogoutCurrent();
        }

        protected override void OnClosed(EventArgs e)
        {
            base.OnClosed(e);
            LogoutCurrent();
        }
    }
}
