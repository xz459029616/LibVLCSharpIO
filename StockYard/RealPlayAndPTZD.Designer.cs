namespace LibVLCSharpLg
{
    partial class RealPlayAndPTZD
    {
        private System.ComponentModel.IContainer components = null;

        protected override void Dispose(bool disposing)
        {
            if (disposing && (components != null))
            {
                components.Dispose();
            }
            base.Dispose(disposing);
        }

        #region Windows Form Designer generated code

        private void InitializeComponent()
        {
            System.Drawing.Color bgDark = System.Drawing.Color.FromArgb(30, 30, 36);
            System.Drawing.Color bgPanel = System.Drawing.Color.FromArgb(43, 43, 52);
            System.Drawing.Color borderColor = System.Drawing.Color.FromArgb(74, 74, 88);
            System.Drawing.Color textLight = System.Drawing.Color.FromArgb(237, 237, 237);
            System.Drawing.Color groupTitle = System.Drawing.Color.FromArgb(156, 196, 255);
            System.Drawing.Color btnBg = System.Drawing.Color.FromArgb(53, 80, 122);
            System.Drawing.Color btnBorder = System.Drawing.Color.FromArgb(91, 127, 181);

            this.realplay_pictureBox = new System.Windows.Forms.PictureBox();
            this.groupBox1 = new System.Windows.Forms.GroupBox();
            this.port_textBox = new System.Windows.Forms.TextBox();
            this.label9 = new System.Windows.Forms.Label();
            this.login_button = new System.Windows.Forms.Button();
            this.name_textBox = new System.Windows.Forms.TextBox();
            this.label8 = new System.Windows.Forms.Label();
            this.pwd_textBox = new System.Windows.Forms.TextBox();
            this.label7 = new System.Windows.Forms.Label();
            this.ip_textBox = new System.Windows.Forms.TextBox();
            this.label6 = new System.Windows.Forms.Label();
            this.help_button = new System.Windows.Forms.Button();
            this.groupBox2 = new System.Windows.Forms.GroupBox();
            this.label5 = new System.Windows.Forms.Label();
            this.streamtype_comboBox = new System.Windows.Forms.ComboBox();
            this.start_realplay_button = new System.Windows.Forms.Button();
            this.groupBox3 = new System.Windows.Forms.GroupBox();
            this.step_comboBox = new System.Windows.Forms.ComboBox();
            this.label10 = new System.Windows.Forms.Label();
            this.label3 = new System.Windows.Forms.Label();
            this.label2 = new System.Windows.Forms.Label();
            this.label1 = new System.Windows.Forms.Label();
            this.apertureadd_button = new System.Windows.Forms.Button();
            this.focusadd_button = new System.Windows.Forms.Button();
            this.zoomadd_button = new System.Windows.Forms.Button();
            this.aperturedec_button = new System.Windows.Forms.Button();
            this.focusdec_button = new System.Windows.Forms.Button();
            this.zoomdec_button = new System.Windows.Forms.Button();
            this.right_button = new System.Windows.Forms.Button();
            this.bottomright_button = new System.Windows.Forms.Button();
            this.bottom_button = new System.Windows.Forms.Button();
            this.bottomleft_button = new System.Windows.Forms.Button();
            this.left_button = new System.Windows.Forms.Button();
            this.topright_button = new System.Windows.Forms.Button();
            this.top_button = new System.Windows.Forms.Button();
            this.topleft_button = new System.Windows.Forms.Button();
            this.groupBox4 = new System.Windows.Forms.GroupBox();
            this.camera_comboBox = new System.Windows.Forms.ComboBox();
            this.label17 = new System.Windows.Forms.Label();
            this.label16 = new System.Windows.Forms.Label();
            this.label12 = new System.Windows.Forms.Label();
            this.label13 = new System.Windows.Forms.Label();
            this.label15 = new System.Windows.Forms.Label();
            this.groupBox5 = new System.Windows.Forms.GroupBox();
            this.dgvPtzCameras = new System.Windows.Forms.DataGridView();
            this.colSelect = new System.Windows.Forms.DataGridViewCheckBoxColumn();
            this.colName = new System.Windows.Forms.DataGridViewTextBoxColumn();
            this.colChannel = new System.Windows.Forms.DataGridViewTextBoxColumn();
            this.colVendor = new System.Windows.Forms.DataGridViewComboBoxColumn();
            this.colUrl = new System.Windows.Forms.DataGridViewTextBoxColumn();
            this.colSource = new System.Windows.Forms.DataGridViewTextBoxColumn();
            this.confirmPtz_button = new System.Windows.Forms.Button();
            this.undoPtz_button = new System.Windows.Forms.Button();
            this.confirmAuth_button = new System.Windows.Forms.Button();
            this.undoAuth_button = new System.Windows.Forms.Button();
            this.addCamera_button = new System.Windows.Forms.Button();
            this.removeCamera_button = new System.Windows.Forms.Button();
            this.newCameraVendor_comboBox = new System.Windows.Forms.ComboBox();
            this.ptzStatus_label = new System.Windows.Forms.Label();
            ((System.ComponentModel.ISupportInitialize)(this.realplay_pictureBox)).BeginInit();
            this.groupBox1.SuspendLayout();
            this.groupBox2.SuspendLayout();
            this.groupBox3.SuspendLayout();
            this.groupBox4.SuspendLayout();
            this.groupBox5.SuspendLayout();
            ((System.ComponentModel.ISupportInitialize)(this.dgvPtzCameras)).BeginInit();
            this.SuspendLayout();
            // 
            // realplay_pictureBox
            // 
            this.realplay_pictureBox.BackColor = System.Drawing.Color.Black;
            this.realplay_pictureBox.BorderStyle = System.Windows.Forms.BorderStyle.FixedSingle;
            this.realplay_pictureBox.Location = new System.Drawing.Point(3, 161);
            this.realplay_pictureBox.Name = "realplay_pictureBox";
            this.realplay_pictureBox.Size = new System.Drawing.Size(648, 273);
            this.realplay_pictureBox.TabIndex = 0;
            this.realplay_pictureBox.TabStop = false;
            // 
            // groupBox1
            // 
            this.groupBox1.BackColor = bgDark;
            this.groupBox1.ForeColor = groupTitle;
            this.groupBox1.Controls.Add(this.port_textBox);
            this.groupBox1.Controls.Add(this.label9);
            this.groupBox1.Controls.Add(this.login_button);
            this.groupBox1.Controls.Add(this.name_textBox);
            this.groupBox1.Controls.Add(this.label8);
            this.groupBox1.Controls.Add(this.pwd_textBox);
            this.groupBox1.Controls.Add(this.label7);
            this.groupBox1.Controls.Add(this.ip_textBox);
            this.groupBox1.Controls.Add(this.label6);
            this.groupBox1.Controls.Add(this.help_button);
            this.groupBox1.Location = new System.Drawing.Point(3, 12);
            this.groupBox1.Name = "groupBox1";
            this.groupBox1.Size = new System.Drawing.Size(855, 55);
            this.groupBox1.TabIndex = 1;
            this.groupBox1.TabStop = false;
            this.groupBox1.Text = "设备授权登录";
            // 
            // port_textBox
            // 
            this.port_textBox.BackColor = bgPanel;
            this.port_textBox.BorderStyle = System.Windows.Forms.BorderStyle.FixedSingle;
            this.port_textBox.Enabled = false;
            this.port_textBox.ForeColor = textLight;
            this.port_textBox.Location = new System.Drawing.Point(242, 21);
            this.port_textBox.Name = "port_textBox";
            this.port_textBox.Size = new System.Drawing.Size(43, 23);
            this.port_textBox.TabIndex = 1;
            this.port_textBox.KeyPress += new System.Windows.Forms.KeyPressEventHandler(this.port_textBox_KeyPress);
            // 
            // label9
            // 
            this.label9.AutoSize = true;
            this.label9.ForeColor = textLight;
            this.label9.Location = new System.Drawing.Point(179, 26);
            this.label9.Name = "label9";
            this.label9.Size = new System.Drawing.Size(35, 12);
            this.label9.TabIndex = 18;
            this.label9.Text = "端口:";
            // 
            // login_button
            // 
            this.login_button.BackColor = btnBg;
            this.login_button.FlatAppearance.BorderColor = btnBorder;
            this.login_button.FlatStyle = System.Windows.Forms.FlatStyle.Flat;
            this.login_button.ForeColor = System.Drawing.Color.White;
            this.login_button.Location = new System.Drawing.Point(686, 21);
            this.login_button.Name = "login_button";
            this.login_button.Size = new System.Drawing.Size(115, 23);
            this.login_button.TabIndex = 4;
            this.login_button.Text = "授权登录";
            this.login_button.UseVisualStyleBackColor = false;
            this.login_button.Click += new System.EventHandler(this.login_button_Click);
            // 
            // name_textBox
            // 
            this.name_textBox.BackColor = bgPanel;
            this.name_textBox.BorderStyle = System.Windows.Forms.BorderStyle.FixedSingle;
            this.name_textBox.Enabled = false;
            this.name_textBox.ForeColor = textLight;
            this.name_textBox.Location = new System.Drawing.Point(364, 21);
            this.name_textBox.Name = "name_textBox";
            this.name_textBox.Size = new System.Drawing.Size(53, 23);
            this.name_textBox.TabIndex = 2;
            // 
            // label8
            // 
            this.label8.AutoSize = true;
            this.label8.ForeColor = textLight;
            this.label8.Location = new System.Drawing.Point(287, 26);
            this.label8.Name = "label8";
            this.label8.Size = new System.Drawing.Size(59, 12);
            this.label8.TabIndex = 13;
            this.label8.Text = "用户账号:";
            // 
            // pwd_textBox
            // 
            this.pwd_textBox.BackColor = bgPanel;
            this.pwd_textBox.BorderStyle = System.Windows.Forms.BorderStyle.FixedSingle;
            this.pwd_textBox.Enabled = false;
            this.pwd_textBox.ForeColor = textLight;
            this.pwd_textBox.Location = new System.Drawing.Point(497, 21);
            this.pwd_textBox.Name = "pwd_textBox";
            this.pwd_textBox.Size = new System.Drawing.Size(103, 23);
            this.pwd_textBox.TabIndex = 3;
            this.pwd_textBox.UseSystemPasswordChar = true;
            // 
            // label7
            // 
            this.label7.AutoSize = true;
            this.label7.ForeColor = textLight;
            this.label7.Location = new System.Drawing.Point(423, 26);
            this.label7.Name = "label7";
            this.label7.Size = new System.Drawing.Size(59, 12);
            this.label7.TabIndex = 11;
            this.label7.Text = "用户密码:";
            // 
            // ip_textBox
            // 
            this.ip_textBox.BackColor = bgPanel;
            this.ip_textBox.BorderStyle = System.Windows.Forms.BorderStyle.FixedSingle;
            this.ip_textBox.Enabled = false;
            this.ip_textBox.ForeColor = textLight;
            this.ip_textBox.Location = new System.Drawing.Point(83, 21);
            this.ip_textBox.Name = "ip_textBox";
            this.ip_textBox.Size = new System.Drawing.Size(92, 23);
            this.ip_textBox.TabIndex = 0;
            // 
            // label6
            // 
            this.label6.AutoSize = true;
            this.label6.ForeColor = textLight;
            this.label6.Location = new System.Drawing.Point(11, 24);
            this.label6.Name = "label6";
            this.label6.Size = new System.Drawing.Size(47, 12);
            this.label6.TabIndex = 9;
            this.label6.Text = "设备IP:";
            // 
            // help_button
            // 
            this.help_button.BackColor = btnBg;
            this.help_button.FlatAppearance.BorderColor = System.Drawing.Color.FromArgb(138, 180, 248);
            this.help_button.FlatStyle = System.Windows.Forms.FlatStyle.Flat;
            this.help_button.Font = new System.Drawing.Font("Microsoft YaHei", 11F, System.Drawing.FontStyle.Bold);
            this.help_button.ForeColor = System.Drawing.Color.White;
            this.help_button.Location = new System.Drawing.Point(816, 21);
            this.help_button.Name = "help_button";
            this.help_button.Size = new System.Drawing.Size(28, 23);
            this.help_button.TabIndex = 19;
            this.help_button.Text = "?";
            this.help_button.UseVisualStyleBackColor = false;
            this.help_button.Click += new System.EventHandler(this.help_button_Click);
            // 
            // groupBox2
            // 
            this.groupBox2.BackColor = bgDark;
            this.groupBox2.ForeColor = groupTitle;
            this.groupBox2.Controls.Add(this.label5);
            this.groupBox2.Controls.Add(this.streamtype_comboBox);
            this.groupBox2.Controls.Add(this.start_realplay_button);
            this.groupBox2.Location = new System.Drawing.Point(658, 72);
            this.groupBox2.Name = "groupBox2";
            this.groupBox2.Size = new System.Drawing.Size(200, 110);
            this.groupBox2.TabIndex = 2;
            this.groupBox2.TabStop = false;
            this.groupBox2.Text = "预览";
            // 
            // label5
            // 
            this.label5.AutoSize = true;
            this.label5.ForeColor = textLight;
            this.label5.Location = new System.Drawing.Point(22, 22);
            this.label5.Name = "label5";
            this.label5.Size = new System.Drawing.Size(59, 12);
            this.label5.TabIndex = 25;
            this.label5.Text = "码流类型:";
            // 
            // streamtype_comboBox
            // 
            this.streamtype_comboBox.BackColor = bgPanel;
            this.streamtype_comboBox.DropDownStyle = System.Windows.Forms.ComboBoxStyle.DropDownList;
            this.streamtype_comboBox.FlatStyle = System.Windows.Forms.FlatStyle.Flat;
            this.streamtype_comboBox.ForeColor = textLight;
            this.streamtype_comboBox.FormattingEnabled = true;
            this.streamtype_comboBox.Items.AddRange(new object[] { "主码流", "辅码流" });
            this.streamtype_comboBox.Location = new System.Drawing.Point(20, 41);
            this.streamtype_comboBox.Name = "streamtype_comboBox";
            this.streamtype_comboBox.Size = new System.Drawing.Size(159, 20);
            this.streamtype_comboBox.TabIndex = 6;
            // 
            // start_realplay_button
            // 
            this.start_realplay_button.BackColor = btnBg;
            this.start_realplay_button.Enabled = false;
            this.start_realplay_button.FlatAppearance.BorderColor = btnBorder;
            this.start_realplay_button.FlatStyle = System.Windows.Forms.FlatStyle.Flat;
            this.start_realplay_button.ForeColor = System.Drawing.Color.White;
            this.start_realplay_button.Location = new System.Drawing.Point(20, 73);
            this.start_realplay_button.Name = "start_realplay_button";
            this.start_realplay_button.Size = new System.Drawing.Size(159, 23);
            this.start_realplay_button.TabIndex = 7;
            this.start_realplay_button.Text = "开始预览";
            this.start_realplay_button.UseVisualStyleBackColor = false;
            this.start_realplay_button.Click += new System.EventHandler(this.start_realplay_button_Click);
            // 
            // groupBox3
            // 
            this.groupBox3.BackColor = bgDark;
            this.groupBox3.ForeColor = groupTitle;
            this.groupBox3.Controls.Add(this.step_comboBox);
            this.groupBox3.Controls.Add(this.label10);
            this.groupBox3.Controls.Add(this.label3);
            this.groupBox3.Controls.Add(this.label2);
            this.groupBox3.Controls.Add(this.label1);
            this.groupBox3.Controls.Add(this.apertureadd_button);
            this.groupBox3.Controls.Add(this.focusadd_button);
            this.groupBox3.Controls.Add(this.zoomadd_button);
            this.groupBox3.Controls.Add(this.aperturedec_button);
            this.groupBox3.Controls.Add(this.focusdec_button);
            this.groupBox3.Controls.Add(this.zoomdec_button);
            this.groupBox3.Controls.Add(this.right_button);
            this.groupBox3.Controls.Add(this.bottomright_button);
            this.groupBox3.Controls.Add(this.bottom_button);
            this.groupBox3.Controls.Add(this.bottomleft_button);
            this.groupBox3.Controls.Add(this.left_button);
            this.groupBox3.Controls.Add(this.topright_button);
            this.groupBox3.Controls.Add(this.top_button);
            this.groupBox3.Controls.Add(this.topleft_button);
            this.groupBox3.Location = new System.Drawing.Point(658, 193);
            this.groupBox3.Name = "groupBox3";
            this.groupBox3.Size = new System.Drawing.Size(200, 245);
            this.groupBox3.TabIndex = 3;
            this.groupBox3.TabStop = false;
            this.groupBox3.Text = "云台控制";
            // 
            // step_comboBox
            // 
            this.step_comboBox.BackColor = bgPanel;
            this.step_comboBox.DropDownStyle = System.Windows.Forms.ComboBoxStyle.DropDownList;
            this.step_comboBox.FlatStyle = System.Windows.Forms.FlatStyle.Flat;
            this.step_comboBox.ForeColor = textLight;
            this.step_comboBox.FormattingEnabled = true;
            this.step_comboBox.Location = new System.Drawing.Point(109, 119);
            this.step_comboBox.Name = "step_comboBox";
            this.step_comboBox.Size = new System.Drawing.Size(65, 20);
            this.step_comboBox.TabIndex = 18;
            this.step_comboBox.SelectedIndexChanged += new System.EventHandler(this.step_comboBox_SelectedIndexChanged);
            // 
            // label10
            // 
            this.label10.AutoSize = true;
            this.label10.ForeColor = textLight;
            this.label10.Location = new System.Drawing.Point(10, 125);
            this.label10.Name = "label10";
            this.label10.Size = new System.Drawing.Size(35, 12);
            this.label10.TabIndex = 17;
            this.label10.Text = "步长:";
            // 
            // label3
            // 
            this.label3.AutoSize = true;
            this.label3.ForeColor = textLight;
            this.label3.Location = new System.Drawing.Point(10, 211);
            this.label3.Name = "label3";
            this.label3.Size = new System.Drawing.Size(35, 12);
            this.label3.TabIndex = 16;
            this.label3.Text = "光圈:";
            // 
            // label2
            // 
            this.label2.AutoSize = true;
            this.label2.ForeColor = textLight;
            this.label2.Location = new System.Drawing.Point(10, 180);
            this.label2.Name = "label2";
            this.label2.Size = new System.Drawing.Size(35, 12);
            this.label2.TabIndex = 15;
            this.label2.Text = "焦距:";
            // 
            // label1
            // 
            this.label1.AutoSize = true;
            this.label1.ForeColor = textLight;
            this.label1.Location = new System.Drawing.Point(10, 149);
            this.label1.Name = "label1";
            this.label1.Size = new System.Drawing.Size(35, 12);
            this.label1.TabIndex = 14;
            this.label1.Text = "缩放:";
            // 
            // apertureadd_button
            // 
            this.apertureadd_button.BackColor = btnBg;
            this.apertureadd_button.Enabled = false;
            this.apertureadd_button.FlatAppearance.BorderColor = btnBorder;
            this.apertureadd_button.FlatStyle = System.Windows.Forms.FlatStyle.Flat;
            this.apertureadd_button.ForeColor = System.Drawing.Color.White;
            this.apertureadd_button.Location = new System.Drawing.Point(109, 205);
            this.apertureadd_button.Name = "apertureadd_button";
            this.apertureadd_button.Size = new System.Drawing.Size(25, 25);
            this.apertureadd_button.TabIndex = 23;
            this.apertureadd_button.Text = "╋";
            this.apertureadd_button.UseVisualStyleBackColor = false;
            this.apertureadd_button.MouseDown += new System.Windows.Forms.MouseEventHandler(this.apertureadd_button_MouseDown);
            this.apertureadd_button.MouseUp += new System.Windows.Forms.MouseEventHandler(this.apertureadd_button_MouseUp);
            // 
            // focusadd_button
            // 
            this.focusadd_button.BackColor = btnBg;
            this.focusadd_button.Enabled = false;
            this.focusadd_button.FlatAppearance.BorderColor = btnBorder;
            this.focusadd_button.FlatStyle = System.Windows.Forms.FlatStyle.Flat;
            this.focusadd_button.ForeColor = System.Drawing.Color.White;
            this.focusadd_button.Location = new System.Drawing.Point(109, 174);
            this.focusadd_button.Name = "focusadd_button";
            this.focusadd_button.Size = new System.Drawing.Size(25, 25);
            this.focusadd_button.TabIndex = 21;
            this.focusadd_button.Text = "╋";
            this.focusadd_button.UseVisualStyleBackColor = false;
            this.focusadd_button.MouseDown += new System.Windows.Forms.MouseEventHandler(this.focusadd_button_MouseDown);
            this.focusadd_button.MouseUp += new System.Windows.Forms.MouseEventHandler(this.focusadd_button_MouseUp);
            // 
            // zoomadd_button
            // 
            this.zoomadd_button.BackColor = btnBg;
            this.zoomadd_button.Enabled = false;
            this.zoomadd_button.FlatAppearance.BorderColor = btnBorder;
            this.zoomadd_button.FlatStyle = System.Windows.Forms.FlatStyle.Flat;
            this.zoomadd_button.ForeColor = System.Drawing.Color.White;
            this.zoomadd_button.Location = new System.Drawing.Point(109, 143);
            this.zoomadd_button.Name = "zoomadd_button";
            this.zoomadd_button.Size = new System.Drawing.Size(25, 25);
            this.zoomadd_button.TabIndex = 19;
            this.zoomadd_button.Text = "╋";
            this.zoomadd_button.UseVisualStyleBackColor = false;
            this.zoomadd_button.MouseDown += new System.Windows.Forms.MouseEventHandler(this.zoomadd_button_MouseDown);
            this.zoomadd_button.MouseUp += new System.Windows.Forms.MouseEventHandler(this.zoomadd_button_MouseUp);
            // 
            // aperturedec_button
            // 
            this.aperturedec_button.BackColor = btnBg;
            this.aperturedec_button.Enabled = false;
            this.aperturedec_button.FlatAppearance.BorderColor = btnBorder;
            this.aperturedec_button.FlatStyle = System.Windows.Forms.FlatStyle.Flat;
            this.aperturedec_button.ForeColor = System.Drawing.Color.White;
            this.aperturedec_button.Location = new System.Drawing.Point(149, 205);
            this.aperturedec_button.Name = "aperturedec_button";
            this.aperturedec_button.Size = new System.Drawing.Size(25, 25);
            this.aperturedec_button.TabIndex = 24;
            this.aperturedec_button.Text = "━";
            this.aperturedec_button.UseVisualStyleBackColor = false;
            this.aperturedec_button.MouseDown += new System.Windows.Forms.MouseEventHandler(this.aperturedec_button_MouseDown);
            this.aperturedec_button.MouseUp += new System.Windows.Forms.MouseEventHandler(this.aperturedec_button_MouseUp);
            // 
            // focusdec_button
            // 
            this.focusdec_button.BackColor = btnBg;
            this.focusdec_button.Enabled = false;
            this.focusdec_button.FlatAppearance.BorderColor = btnBorder;
            this.focusdec_button.FlatStyle = System.Windows.Forms.FlatStyle.Flat;
            this.focusdec_button.ForeColor = System.Drawing.Color.White;
            this.focusdec_button.Location = new System.Drawing.Point(149, 174);
            this.focusdec_button.Name = "focusdec_button";
            this.focusdec_button.Size = new System.Drawing.Size(25, 25);
            this.focusdec_button.TabIndex = 22;
            this.focusdec_button.Text = "━";
            this.focusdec_button.UseVisualStyleBackColor = false;
            this.focusdec_button.MouseDown += new System.Windows.Forms.MouseEventHandler(this.focusdec_button_MouseDown);
            this.focusdec_button.MouseUp += new System.Windows.Forms.MouseEventHandler(this.focusdec_button_MouseUp);
            // 
            // zoomdec_button
            // 
            this.zoomdec_button.BackColor = btnBg;
            this.zoomdec_button.Enabled = false;
            this.zoomdec_button.FlatAppearance.BorderColor = btnBorder;
            this.zoomdec_button.FlatStyle = System.Windows.Forms.FlatStyle.Flat;
            this.zoomdec_button.ForeColor = System.Drawing.Color.White;
            this.zoomdec_button.Location = new System.Drawing.Point(149, 143);
            this.zoomdec_button.Name = "zoomdec_button";
            this.zoomdec_button.Size = new System.Drawing.Size(25, 25);
            this.zoomdec_button.TabIndex = 20;
            this.zoomdec_button.Text = "━";
            this.zoomdec_button.UseVisualStyleBackColor = false;
            this.zoomdec_button.MouseDown += new System.Windows.Forms.MouseEventHandler(this.zoomdec_button_MouseDown);
            this.zoomdec_button.MouseUp += new System.Windows.Forms.MouseEventHandler(this.zoomdec_button_MouseUp);
            // 
            // right_button
            // 
            this.right_button.BackColor = btnBg;
            this.right_button.Enabled = false;
            this.right_button.FlatAppearance.BorderColor = btnBorder;
            this.right_button.FlatStyle = System.Windows.Forms.FlatStyle.Flat;
            this.right_button.ForeColor = System.Drawing.Color.White;
            this.right_button.Location = new System.Drawing.Point(139, 53);
            this.right_button.Name = "right_button";
            this.right_button.Size = new System.Drawing.Size(25, 25);
            this.right_button.TabIndex = 14;
            this.right_button.Text = "→";
            this.right_button.UseVisualStyleBackColor = false;
            this.right_button.MouseDown += new System.Windows.Forms.MouseEventHandler(this.right_button_MouseDown);
            this.right_button.MouseUp += new System.Windows.Forms.MouseEventHandler(this.right_button_MouseUp);
            // 
            // bottomright_button
            // 
            this.bottomright_button.BackColor = btnBg;
            this.bottomright_button.Enabled = false;
            this.bottomright_button.FlatAppearance.BorderColor = btnBorder;
            this.bottomright_button.FlatStyle = System.Windows.Forms.FlatStyle.Flat;
            this.bottomright_button.ForeColor = System.Drawing.Color.White;
            this.bottomright_button.Location = new System.Drawing.Point(139, 89);
            this.bottomright_button.Name = "bottomright_button";
            this.bottomright_button.Size = new System.Drawing.Size(25, 25);
            this.bottomright_button.TabIndex = 17;
            this.bottomright_button.Text = "↘";
            this.bottomright_button.UseVisualStyleBackColor = false;
            this.bottomright_button.MouseDown += new System.Windows.Forms.MouseEventHandler(this.bottomright_button_MouseDown);
            this.bottomright_button.MouseUp += new System.Windows.Forms.MouseEventHandler(this.bottomright_button_MouseUp);
            // 
            // bottom_button
            // 
            this.bottom_button.BackColor = btnBg;
            this.bottom_button.Enabled = false;
            this.bottom_button.FlatAppearance.BorderColor = btnBorder;
            this.bottom_button.FlatStyle = System.Windows.Forms.FlatStyle.Flat;
            this.bottom_button.ForeColor = System.Drawing.Color.White;
            this.bottom_button.Location = new System.Drawing.Point(86, 89);
            this.bottom_button.Name = "bottom_button";
            this.bottom_button.Size = new System.Drawing.Size(25, 25);
            this.bottom_button.TabIndex = 16;
            this.bottom_button.Text = "↓";
            this.bottom_button.UseVisualStyleBackColor = false;
            this.bottom_button.MouseDown += new System.Windows.Forms.MouseEventHandler(this.bottom_button_MouseDown);
            this.bottom_button.MouseUp += new System.Windows.Forms.MouseEventHandler(this.bottom_button_MouseUp);
            // 
            // bottomleft_button
            // 
            this.bottomleft_button.BackColor = btnBg;
            this.bottomleft_button.Enabled = false;
            this.bottomleft_button.FlatAppearance.BorderColor = btnBorder;
            this.bottomleft_button.FlatStyle = System.Windows.Forms.FlatStyle.Flat;
            this.bottomleft_button.ForeColor = System.Drawing.Color.White;
            this.bottomleft_button.Location = new System.Drawing.Point(34, 89);
            this.bottomleft_button.Name = "bottomleft_button";
            this.bottomleft_button.Size = new System.Drawing.Size(25, 25);
            this.bottomleft_button.TabIndex = 15;
            this.bottomleft_button.Text = "↙";
            this.bottomleft_button.UseVisualStyleBackColor = false;
            this.bottomleft_button.MouseDown += new System.Windows.Forms.MouseEventHandler(this.bottomleft_button_MouseDown);
            this.bottomleft_button.MouseUp += new System.Windows.Forms.MouseEventHandler(this.bottomleft_button_MouseUp);
            // 
            // left_button
            // 
            this.left_button.BackColor = btnBg;
            this.left_button.Enabled = false;
            this.left_button.FlatAppearance.BorderColor = btnBorder;
            this.left_button.FlatStyle = System.Windows.Forms.FlatStyle.Flat;
            this.left_button.ForeColor = System.Drawing.Color.White;
            this.left_button.Location = new System.Drawing.Point(34, 53);
            this.left_button.Name = "left_button";
            this.left_button.Size = new System.Drawing.Size(25, 25);
            this.left_button.TabIndex = 13;
            this.left_button.Text = "←";
            this.left_button.UseVisualStyleBackColor = false;
            this.left_button.MouseDown += new System.Windows.Forms.MouseEventHandler(this.left_button_MouseDown);
            this.left_button.MouseUp += new System.Windows.Forms.MouseEventHandler(this.left_button_MouseUp);
            // 
            // topright_button
            // 
            this.topright_button.BackColor = btnBg;
            this.topright_button.Enabled = false;
            this.topright_button.FlatAppearance.BorderColor = btnBorder;
            this.topright_button.FlatStyle = System.Windows.Forms.FlatStyle.Flat;
            this.topright_button.ForeColor = System.Drawing.Color.White;
            this.topright_button.Location = new System.Drawing.Point(139, 17);
            this.topright_button.Name = "topright_button";
            this.topright_button.Size = new System.Drawing.Size(25, 25);
            this.topright_button.TabIndex = 12;
            this.topright_button.Text = "↗";
            this.topright_button.UseVisualStyleBackColor = false;
            this.topright_button.MouseDown += new System.Windows.Forms.MouseEventHandler(this.topright_button_MouseDown);
            this.topright_button.MouseUp += new System.Windows.Forms.MouseEventHandler(this.topright_button_MouseUp);
            // 
            // top_button
            // 
            this.top_button.BackColor = btnBg;
            this.top_button.Enabled = false;
            this.top_button.FlatAppearance.BorderColor = btnBorder;
            this.top_button.FlatStyle = System.Windows.Forms.FlatStyle.Flat;
            this.top_button.ForeColor = System.Drawing.Color.White;
            this.top_button.Location = new System.Drawing.Point(86, 17);
            this.top_button.Name = "top_button";
            this.top_button.Size = new System.Drawing.Size(25, 25);
            this.top_button.TabIndex = 11;
            this.top_button.Text = "↑";
            this.top_button.UseVisualStyleBackColor = false;
            this.top_button.MouseDown += new System.Windows.Forms.MouseEventHandler(this.top_button_MouseDown);
            this.top_button.MouseUp += new System.Windows.Forms.MouseEventHandler(this.top_button_MouseUp);
            // 
            // topleft_button
            // 
            this.topleft_button.BackColor = btnBg;
            this.topleft_button.Enabled = false;
            this.topleft_button.FlatAppearance.BorderColor = btnBorder;
            this.topleft_button.FlatStyle = System.Windows.Forms.FlatStyle.Flat;
            this.topleft_button.ForeColor = System.Drawing.Color.White;
            this.topleft_button.Location = new System.Drawing.Point(34, 17);
            this.topleft_button.Name = "topleft_button";
            this.topleft_button.Size = new System.Drawing.Size(25, 25);
            this.topleft_button.TabIndex = 10;
            this.topleft_button.Text = "↖";
            this.topleft_button.UseVisualStyleBackColor = false;
            this.topleft_button.MouseDown += new System.Windows.Forms.MouseEventHandler(this.topleft_button_MouseDown);
            this.topleft_button.MouseUp += new System.Windows.Forms.MouseEventHandler(this.topleft_button_MouseUp);
            // 
            // groupBox4
            // 
            this.groupBox4.BackColor = bgDark;
            this.groupBox4.ForeColor = groupTitle;
            this.groupBox4.Controls.Add(this.camera_comboBox);
            this.groupBox4.Controls.Add(this.label17);
            this.groupBox4.Controls.Add(this.label16);
            this.groupBox4.Controls.Add(this.label12);
            this.groupBox4.Controls.Add(this.label13);
            this.groupBox4.Controls.Add(this.label15);
            this.groupBox4.Location = new System.Drawing.Point(3, 76);
            this.groupBox4.Name = "groupBox4";
            this.groupBox4.Size = new System.Drawing.Size(648, 62);
            this.groupBox4.TabIndex = 5;
            this.groupBox4.TabStop = false;
            this.groupBox4.Text = "球机切换（自动切换大华/海康并保留预览与云台）";
            // 
            // camera_comboBox
            // 
            this.camera_comboBox.BackColor = bgPanel;
            this.camera_comboBox.DropDownStyle = System.Windows.Forms.ComboBoxStyle.DropDownList;
            this.camera_comboBox.FlatStyle = System.Windows.Forms.FlatStyle.Flat;
            this.camera_comboBox.ForeColor = textLight;
            this.camera_comboBox.FormattingEnabled = true;
            this.camera_comboBox.Location = new System.Drawing.Point(454, 19);
            this.camera_comboBox.Name = "camera_comboBox";
            this.camera_comboBox.Size = new System.Drawing.Size(184, 20);
            this.camera_comboBox.TabIndex = 22;
            this.camera_comboBox.SelectedIndexChanged += new System.EventHandler(this.camera_comboBox_SelectedIndexChanged);
            // 
            // label17
            // 
            this.label17.AutoSize = true;
            this.label17.ForeColor = textLight;
            this.label17.Location = new System.Drawing.Point(216, 23);
            this.label17.Name = "label17";
            this.label17.Size = new System.Drawing.Size(11, 12);
            this.label17.TabIndex = 21;
            this.label17.Text = "1";
            // 
            // label16
            // 
            this.label16.AutoSize = true;
            this.label16.ForeColor = textLight;
            this.label16.Location = new System.Drawing.Point(46, 24);
            this.label16.Name = "label16";
            this.label16.Size = new System.Drawing.Size(47, 12);
            this.label16.TabIndex = 19;
            this.label16.Text = "label16";
            // 
            // label12
            // 
            this.label12.AutoSize = true;
            this.label12.ForeColor = textLight;
            this.label12.Location = new System.Drawing.Point(148, 23);
            this.label12.Name = "label12";
            this.label12.Size = new System.Drawing.Size(59, 12);
            this.label12.TabIndex = 18;
            this.label12.Text = "选择通道:";
            // 
            // label13
            // 
            this.label13.AutoSize = true;
            this.label13.ForeColor = textLight;
            this.label13.Location = new System.Drawing.Point(377, 23);
            this.label13.Name = "label13";
            this.label13.Size = new System.Drawing.Size(71, 12);
            this.label13.TabIndex = 13;
            this.label13.Text = "选择球机:";
            // 
            // label15
            // 
            this.label15.AutoSize = true;
            this.label15.ForeColor = textLight;
            this.label15.Location = new System.Drawing.Point(11, 24);
            this.label15.Name = "label15";
            this.label15.Size = new System.Drawing.Size(35, 12);
            this.label15.TabIndex = 9;
            this.label15.Text = "设备:";
            // 
            // groupBox5
            // 
            this.groupBox5.BackColor = bgDark;
            this.groupBox5.ForeColor = groupTitle;
            this.groupBox5.Controls.Add(this.dgvPtzCameras);
            this.groupBox5.Controls.Add(this.confirmPtz_button);
            this.groupBox5.Controls.Add(this.undoPtz_button);
            this.groupBox5.Controls.Add(this.confirmAuth_button);
            this.groupBox5.Controls.Add(this.undoAuth_button);
            this.groupBox5.Controls.Add(this.addCamera_button);
            this.groupBox5.Controls.Add(this.removeCamera_button);
            this.groupBox5.Controls.Add(this.newCameraVendor_comboBox);
            this.groupBox5.Controls.Add(this.ptzStatus_label);
            this.groupBox5.Location = new System.Drawing.Point(3, 440);
            this.groupBox5.Name = "groupBox5";
            this.groupBox5.Size = new System.Drawing.Size(855, 234);
            this.groupBox5.TabIndex = 6;
            this.groupBox5.TabStop = false;
            this.groupBox5.Text = "当前大机流媒体设备（来自设置，勾选并逐台指定大华/海康后确认，撤回可重选）";
            // 
            // dgvPtzCameras
            // 
            this.dgvPtzCameras.AllowUserToAddRows = false;
            this.dgvPtzCameras.AllowUserToDeleteRows = false;
            this.dgvPtzCameras.AllowUserToResizeColumns = false;
            this.dgvPtzCameras.AllowUserToResizeRows = false;
            this.dgvPtzCameras.BackgroundColor = bgPanel;
            this.dgvPtzCameras.BorderStyle = System.Windows.Forms.BorderStyle.FixedSingle;
            this.dgvPtzCameras.CellBorderStyle = System.Windows.Forms.DataGridViewCellBorderStyle.SingleHorizontal;
            this.dgvPtzCameras.ColumnHeadersBorderStyle = System.Windows.Forms.DataGridViewHeaderBorderStyle.Single;
            this.dgvPtzCameras.ColumnHeadersHeightSizeMode = System.Windows.Forms.DataGridViewColumnHeadersHeightSizeMode.AutoSize;
            this.dgvPtzCameras.ColumnHeadersDefaultCellStyle.BackColor = bgDark;
            this.dgvPtzCameras.ColumnHeadersDefaultCellStyle.ForeColor = groupTitle;
            this.dgvPtzCameras.ColumnHeadersDefaultCellStyle.SelectionBackColor = bgDark;
            this.dgvPtzCameras.Columns.AddRange(new System.Windows.Forms.DataGridViewColumn[] {
            this.colSelect, this.colName, this.colChannel, this.colVendor, this.colUrl, this.colSource});
            this.dgvPtzCameras.DefaultCellStyle.BackColor = bgPanel;
            this.dgvPtzCameras.DefaultCellStyle.ForeColor = System.Drawing.Color.FromArgb(242, 242, 242);
            this.dgvPtzCameras.DefaultCellStyle.SelectionBackColor = btnBg;
            this.dgvPtzCameras.DefaultCellStyle.SelectionForeColor = System.Drawing.Color.White;
            this.dgvPtzCameras.EnableHeadersVisualStyles = false;
            this.dgvPtzCameras.GridColor = borderColor;
            this.dgvPtzCameras.Location = new System.Drawing.Point(10, 20);
            this.dgvPtzCameras.Name = "dgvPtzCameras";
            this.dgvPtzCameras.ReadOnly = false;
            this.dgvPtzCameras.RowHeadersVisible = false;
            this.dgvPtzCameras.RowTemplate.Height = 22;
            this.dgvPtzCameras.ScrollBars = System.Windows.Forms.ScrollBars.Vertical;
            this.dgvPtzCameras.SelectionMode = System.Windows.Forms.DataGridViewSelectionMode.FullRowSelect;
            this.dgvPtzCameras.Size = new System.Drawing.Size(834, 160);
            this.dgvPtzCameras.TabIndex = 0;
            this.dgvPtzCameras.CurrentCellDirtyStateChanged += new System.EventHandler(this.dgvPtzCameras_CurrentCellDirtyStateChanged);
            this.dgvPtzCameras.CellValueChanged += new System.Windows.Forms.DataGridViewCellEventHandler(this.dgvPtzCameras_CellValueChanged);
            // 
            // colSelect
            // 
            this.colSelect.HeaderText = "选为球机";
            this.colSelect.Name = "colSelect";
            this.colSelect.Width = 72;
            // 
            // colName
            // 
            this.colName.HeaderText = "设备名称（设置）";
            this.colName.Name = "colName";
            this.colName.ReadOnly = true;
            this.colName.Width = 165;
            // 
            // colChannel
            // 
            this.colChannel.HeaderText = "通道";
            this.colChannel.Name = "colChannel";
            this.colChannel.ReadOnly = true;
            this.colChannel.Width = 44;
            // 
            // colVendor
            // 
            this.colVendor.HeaderText = "厂商";
            this.colVendor.Items.AddRange(new object[] { "大华", "海康威视" });
            this.colVendor.Name = "colVendor";
            this.colVendor.Width = 88;
            // 
            // colUrl
            // 
            this.colUrl.HeaderText = "流媒体地址（设置，与设备名称一一对应）";
            this.colUrl.Name = "colUrl";
            this.colUrl.ReadOnly = true;
            this.colUrl.Width = 380;
            // 
            // colSource
            // 
            this.colSource.HeaderText = "来源";
            this.colSource.Name = "colSource";
            this.colSource.ReadOnly = true;
            this.colSource.Width = 55;
            // 
            // confirmPtz_button
            // 
            this.confirmPtz_button.BackColor = btnBg;
            this.confirmPtz_button.FlatAppearance.BorderColor = btnBorder;
            this.confirmPtz_button.FlatStyle = System.Windows.Forms.FlatStyle.Flat;
            this.confirmPtz_button.ForeColor = System.Drawing.Color.White;
            this.confirmPtz_button.Location = new System.Drawing.Point(10, 184);
            this.confirmPtz_button.Name = "confirmPtz_button";
            this.confirmPtz_button.Size = new System.Drawing.Size(110, 26);
            this.confirmPtz_button.TabIndex = 3;
            this.confirmPtz_button.Text = "确认球机";
            this.confirmPtz_button.UseVisualStyleBackColor = false;
            this.confirmPtz_button.Click += new System.EventHandler(this.confirmPtz_button_Click);
            // 
            // undoPtz_button
            // 
            this.undoPtz_button.BackColor = btnBg;
            this.undoPtz_button.FlatAppearance.BorderColor = btnBorder;
            this.undoPtz_button.FlatStyle = System.Windows.Forms.FlatStyle.Flat;
            this.undoPtz_button.ForeColor = System.Drawing.Color.White;
            this.undoPtz_button.Location = new System.Drawing.Point(128, 184);
            this.undoPtz_button.Name = "undoPtz_button";
            this.undoPtz_button.Size = new System.Drawing.Size(110, 26);
            this.undoPtz_button.TabIndex = 4;
            this.undoPtz_button.Text = "撤回重选";
            this.undoPtz_button.UseVisualStyleBackColor = false;
            this.undoPtz_button.Click += new System.EventHandler(this.undoPtz_button_Click);
            // 
            // confirmAuth_button
            // 
            this.confirmAuth_button.BackColor = btnBg;
            this.confirmAuth_button.FlatAppearance.BorderColor = btnBorder;
            this.confirmAuth_button.FlatStyle = System.Windows.Forms.FlatStyle.Flat;
            this.confirmAuth_button.ForeColor = System.Drawing.Color.White;
            this.confirmAuth_button.Location = new System.Drawing.Point(246, 184);
            this.confirmAuth_button.Name = "confirmAuth_button";
            this.confirmAuth_button.Size = new System.Drawing.Size(115, 26);
            this.confirmAuth_button.TabIndex = 5;
            this.confirmAuth_button.Text = "确认授权信息";
            this.confirmAuth_button.UseVisualStyleBackColor = false;
            this.confirmAuth_button.Click += new System.EventHandler(this.confirmAuth_button_Click);
            // 
            // undoAuth_button
            // 
            this.undoAuth_button.BackColor = btnBg;
            this.undoAuth_button.FlatAppearance.BorderColor = btnBorder;
            this.undoAuth_button.FlatStyle = System.Windows.Forms.FlatStyle.Flat;
            this.undoAuth_button.ForeColor = System.Drawing.Color.White;
            this.undoAuth_button.Location = new System.Drawing.Point(369, 184);
            this.undoAuth_button.Name = "undoAuth_button";
            this.undoAuth_button.Size = new System.Drawing.Size(115, 26);
            this.undoAuth_button.TabIndex = 6;
            this.undoAuth_button.Text = "撤回授权";
            this.undoAuth_button.UseVisualStyleBackColor = false;
            this.undoAuth_button.Click += new System.EventHandler(this.undoAuth_button_Click);
            // 
            // addCamera_button
            // 
            this.addCamera_button.BackColor = btnBg;
            this.addCamera_button.FlatAppearance.BorderColor = btnBorder;
            this.addCamera_button.FlatStyle = System.Windows.Forms.FlatStyle.Flat;
            this.addCamera_button.ForeColor = System.Drawing.Color.White;
            this.addCamera_button.Location = new System.Drawing.Point(492, 184);
            this.addCamera_button.Name = "addCamera_button";
            this.addCamera_button.Size = new System.Drawing.Size(110, 26);
            this.addCamera_button.TabIndex = 7;
            this.addCamera_button.Text = "新增球机";
            this.addCamera_button.UseVisualStyleBackColor = false;
            this.addCamera_button.Click += new System.EventHandler(this.addCamera_button_Click);
            // 
            // removeCamera_button
            // 
            this.removeCamera_button.BackColor = btnBg;
            this.removeCamera_button.FlatAppearance.BorderColor = btnBorder;
            this.removeCamera_button.FlatStyle = System.Windows.Forms.FlatStyle.Flat;
            this.removeCamera_button.ForeColor = System.Drawing.Color.White;
            this.removeCamera_button.Location = new System.Drawing.Point(610, 184);
            this.removeCamera_button.Name = "removeCamera_button";
            this.removeCamera_button.Size = new System.Drawing.Size(234, 26);
            this.removeCamera_button.TabIndex = 8;
            this.removeCamera_button.Text = "删除自定义球机";
            this.removeCamera_button.UseVisualStyleBackColor = false;
            this.removeCamera_button.Click += new System.EventHandler(this.removeCamera_button_Click);
            // 
            // newCameraVendor_comboBox
            // 
            this.newCameraVendor_comboBox.BackColor = bgPanel;
            this.newCameraVendor_comboBox.DropDownStyle = System.Windows.Forms.ComboBoxStyle.DropDownList;
            this.newCameraVendor_comboBox.FlatStyle = System.Windows.Forms.FlatStyle.Flat;
            this.newCameraVendor_comboBox.ForeColor = textLight;
            this.newCameraVendor_comboBox.Items.AddRange(new object[] { "大华", "海康威视" });
            this.newCameraVendor_comboBox.Location = new System.Drawing.Point(750, 210);
            this.newCameraVendor_comboBox.Name = "newCameraVendor_comboBox";
            this.newCameraVendor_comboBox.Size = new System.Drawing.Size(94, 18);
            this.newCameraVendor_comboBox.TabIndex = 10;
            this.newCameraVendor_comboBox.SelectedIndex = 0;
            // 
            // ptzStatus_label
            // 
            this.ptzStatus_label.AutoEllipsis = true;
            this.ptzStatus_label.ForeColor = groupTitle;
            this.ptzStatus_label.Location = new System.Drawing.Point(10, 211);
            this.ptzStatus_label.Name = "ptzStatus_label";
            this.ptzStatus_label.Size = new System.Drawing.Size(730, 16);
            this.ptzStatus_label.TabIndex = 9;
            this.ptzStatus_label.Text = "设备来自当前大机对应的设置流媒体；勾选并逐台指定厂商后确认，撤回可恢复。";
            // 
            // RealPlayAndPTZD
            // 
            this.AutoScaleDimensions = new System.Drawing.SizeF(6F, 12F);
            this.AutoScaleMode = System.Windows.Forms.AutoScaleMode.Font;
            this.AutoSizeMode = System.Windows.Forms.AutoSizeMode.GrowAndShrink;
            this.BackColor = bgDark;
            this.ClientSize = new System.Drawing.Size(860, 676);
            this.Controls.Add(this.groupBox5);
            this.Controls.Add(this.groupBox4);
            this.Controls.Add(this.groupBox3);
            this.Controls.Add(this.groupBox2);
            this.Controls.Add(this.groupBox1);
            this.Controls.Add(this.realplay_pictureBox);
            this.Font = new System.Drawing.Font("Microsoft YaHei", 9F, System.Drawing.FontStyle.Regular, System.Drawing.GraphicsUnit.Point, ((byte)(134)));
            this.ForeColor = textLight;
            this.MaximizeBox = false;
            this.Name = "RealPlayAndPTZD";
            this.StartPosition = System.Windows.Forms.FormStartPosition.CenterScreen;
            this.Text = "涟钢球机云管理平台";
            this.FormClosing += new System.Windows.Forms.FormClosingEventHandler(this.RealPlayAndPTZD_FormClosing);
            ((System.ComponentModel.ISupportInitialize)(this.realplay_pictureBox)).EndInit();
            this.groupBox1.ResumeLayout(false);
            this.groupBox1.PerformLayout();
            this.groupBox2.ResumeLayout(false);
            this.groupBox2.PerformLayout();
            this.groupBox3.ResumeLayout(false);
            this.groupBox3.PerformLayout();
            this.groupBox4.ResumeLayout(false);
            this.groupBox4.PerformLayout();
            this.groupBox5.ResumeLayout(false);
            this.groupBox5.PerformLayout();
            ((System.ComponentModel.ISupportInitialize)(this.dgvPtzCameras)).EndInit();
            this.ResumeLayout(false);
        }

        #endregion

        private System.Windows.Forms.PictureBox realplay_pictureBox;
        private System.Windows.Forms.GroupBox groupBox1;
        private System.Windows.Forms.Button login_button;
        private System.Windows.Forms.TextBox name_textBox;
        private System.Windows.Forms.Label label8;
        private System.Windows.Forms.TextBox pwd_textBox;
        private System.Windows.Forms.Label label7;
        private System.Windows.Forms.TextBox ip_textBox;
        private System.Windows.Forms.Label label6;
        private System.Windows.Forms.GroupBox groupBox2;
        private System.Windows.Forms.GroupBox groupBox3;
        private System.Windows.Forms.Label label3;
        private System.Windows.Forms.Label label2;
        private System.Windows.Forms.Label label1;
        private System.Windows.Forms.Button apertureadd_button;
        private System.Windows.Forms.Button focusadd_button;
        private System.Windows.Forms.Button zoomadd_button;
        private System.Windows.Forms.Button aperturedec_button;
        private System.Windows.Forms.Button focusdec_button;
        private System.Windows.Forms.Button zoomdec_button;
        private System.Windows.Forms.Button right_button;
        private System.Windows.Forms.Button bottomright_button;
        private System.Windows.Forms.Button bottom_button;
        private System.Windows.Forms.Button bottomleft_button;
        private System.Windows.Forms.Button left_button;
        private System.Windows.Forms.Button topright_button;
        private System.Windows.Forms.Button top_button;
        private System.Windows.Forms.Button topleft_button;
        private System.Windows.Forms.TextBox port_textBox;
        private System.Windows.Forms.Label label9;
        private System.Windows.Forms.ComboBox streamtype_comboBox;
        private System.Windows.Forms.Button start_realplay_button;
        private System.Windows.Forms.Label label5;
        private System.Windows.Forms.Label label10;
        private System.Windows.Forms.ComboBox step_comboBox;
        private System.Windows.Forms.GroupBox groupBox4;
        private System.Windows.Forms.Label label12;
        private System.Windows.Forms.Label label13;
        private System.Windows.Forms.Label label15;
        private System.Windows.Forms.Label label16;
        private System.Windows.Forms.Label label17;
        private System.Windows.Forms.ComboBox camera_comboBox;
        private System.Windows.Forms.GroupBox groupBox5;
        private System.Windows.Forms.DataGridView dgvPtzCameras;
        private System.Windows.Forms.DataGridViewCheckBoxColumn colSelect;
        private System.Windows.Forms.DataGridViewTextBoxColumn colName;
        private System.Windows.Forms.DataGridViewTextBoxColumn colChannel;
        private System.Windows.Forms.DataGridViewComboBoxColumn colVendor;
        private System.Windows.Forms.DataGridViewTextBoxColumn colUrl;
        private System.Windows.Forms.DataGridViewTextBoxColumn colSource;
        private System.Windows.Forms.Button confirmPtz_button;
        private System.Windows.Forms.Button undoPtz_button;
        private System.Windows.Forms.Button confirmAuth_button;
        private System.Windows.Forms.Button undoAuth_button;
        private System.Windows.Forms.Button addCamera_button;
        private System.Windows.Forms.Button removeCamera_button;
        private System.Windows.Forms.ComboBox newCameraVendor_comboBox;
        private System.Windows.Forms.Label ptzStatus_label;
        private System.Windows.Forms.Button help_button;
    }
}
