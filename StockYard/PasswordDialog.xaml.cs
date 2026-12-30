using LibVLCSharpLg.common;
using System.Windows;
using System.Windows.Input;

namespace LibVLCSharpLg
{
    /// <summary>设置登录密码验证弹窗，密码取自 App.config 的 VideoSettingsPassword</summary>
    public partial class PasswordDialog : Window
    {
        public bool IsAuthenticated { get; private set; }

        public PasswordDialog()
        {
            InitializeComponent();
            Loaded += (s, e) => PasswordInputBox.Focus();
        }

        private void TryConfirm()
        {
            if (AppPassword.Validate(PasswordInputBox.Password))
            {
                IsAuthenticated = true;
                DialogResult = true;
                Close();
                return;
            }
            ErrorText.Text = "密码不正确，请重新输入。";
            PasswordInputBox.SelectAll();
            PasswordInputBox.Focus();
        }

        private void OkButton_Click(object sender, RoutedEventArgs e)
        {
            TryConfirm();
        }

        private void CancelButton_Click(object sender, RoutedEventArgs e)
        {
            IsAuthenticated = false;
            DialogResult = false;
            Close();
        }

        private void PasswordInputBox_KeyDown(object sender, KeyEventArgs e)
        {
            if (e.Key == Key.Enter)
            {
                e.Handled = true;
                TryConfirm();
            }
        }
    }
}
