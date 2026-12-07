using RentMTB.Client.Network;
using RentMTB.Client.GUI.Main;

namespace RentMTB.Client.GUI.Accounts;

public sealed class LoginForm : Form
{
    public LoginForm(TcpClientService network)
    {
        Text = "RentMTB - Đăng nhập";
        Width = 500;
        Height = 440;
        StartPosition = FormStartPosition.CenterScreen;
        FormBorderStyle = FormBorderStyle.FixedDialog;
        MaximizeBox = false;

        var panel = new FlowLayoutPanel
        {
            Dock = DockStyle.Fill,
            FlowDirection = FlowDirection.TopDown,
            WrapContents = false,
            Padding = new Padding(25)
        };

        var title = new Label
        {
            Text = "HỆ THỐNG CHO THUÊ XE MÁY",
            Font = new Font("Segoe UI", 15, FontStyle.Bold),
            AutoSize = true,
            ForeColor = Color.DarkBlue
        };

        var email = new TextBox
        {
            Width = 410,
            PlaceholderText = "Nhập email"
        };

        var password = new TextBox
        {
            Width = 410,
            UseSystemPasswordChar = true,
            PlaceholderText = "Nhập mật khẩu"
        };

        var showPassword = new CheckBox
        {
            Text = "Hiện mật khẩu",
            AutoSize = true
        };

        var login = new Button
        {
            Text = "Đăng nhập",
            Width = 410,
            Height = 40
        };

        var register = new Button
        {
            Text = "Đăng ký khách hàng",
            Width = 410,
            Height = 40
        };

        showPassword.CheckedChanged += (_, _) =>
        {
            password.UseSystemPasswordChar =
                !showPassword.Checked;
        };

        panel.Controls.AddRange([
            title,
            new Label { Text = "Email", AutoSize = true },
            email,
            new Label { Text = "Mật khẩu", AutoSize = true },
            password,
            showPassword,
            login,
            register
        ]);

        Controls.Add(panel);
        AcceptButton = login;

        login.Click += async (_, _) =>
        {
            if (string.IsNullOrWhiteSpace(email.Text) ||
                string.IsNullOrWhiteSpace(password.Text))
            {
                MessageBox.Show(
                    "Vui lòng nhập đầy đủ email và mật khẩu!");
                return;
            }

            panel.Enabled = false;

            try
            {
                var r = await network.SendAsync("LOGIN", new
                {
                    email = email.Text.Trim(),
                    password = password.Text
                });

                if (!r.Success)
                {
                    MessageBox.Show(r.Message);
                    return;
                }

                password.Clear();
                showPassword.Checked = false;
                Hide();

                using var main = new MainForm(network, r.Data);
                main.ShowDialog();

                await network.SendAsync("LOGOUT");
            }
            catch (Exception ex)
            {
                MessageBox.Show(ex.Message);
                Close();
            }
            finally
            {
                if (!IsDisposed)
                {
                    Show();
                    panel.Enabled = true;
                }
            }
        };

        register.Click += (_, _) =>
        {
            using var f = new ActionForm(
                network,
                "Đăng ký",
                "REGISTER",
                [
                    new("name", "Họ tên"),
                    new("email", "Email"),
                    new("phone", "Điện thoại"),
                    new("password",
                        "Mật khẩu (ít nhất 8 ký tự)",
                        "password")
                ]);

            f.ShowDialog(this);
        };
    }
}