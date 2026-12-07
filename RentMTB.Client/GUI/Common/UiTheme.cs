namespace RentMTB.Client.GUI.Common;

internal static class UiTheme
{
    internal static readonly Color Navy = Color.FromArgb(20, 38, 60);
    internal static readonly Color Accent = Color.FromArgb(0, 117, 121);
    internal static readonly Color Canvas = Color.FromArgb(241, 245, 249);
    internal static readonly Color Ink = Color.FromArgb(30, 49, 68);
    internal static readonly Color Muted = Color.FromArgb(91, 110, 130);
    internal static void ButtonStyle(Button b, bool primary = false)
    {
        b.FlatStyle = FlatStyle.Flat;
        b.FlatAppearance.BorderSize = primary ? 0 : 1;
        b.FlatAppearance.BorderColor = Color.FromArgb(204, 216, 226);
        b.FlatAppearance.MouseOverBackColor = primary ? Color.FromArgb(0, 92, 96) : Color.FromArgb(224, 241, 241);
        b.BackColor = primary ? Accent : Color.White;
        b.ForeColor = primary ? Color.White : Ink;
        b.Cursor = Cursors.Hand;
        b.UseVisualStyleBackColor = false;
    }
    internal static void Apply(Form form)
    {
        form.BackColor = Canvas;
        form.ForeColor = Ink;
        form.Font = new Font("Segoe UI", 10F);
        form.StartPosition = FormStartPosition.CenterParent;
        void Walk(Control parent)
        {
            foreach (Control c in parent.Controls)
            {
                switch (c)
                {
                    case DataGridView g:
                        g.BackgroundColor = Color.White;
                        g.BorderStyle = BorderStyle.None;
                        g.GridColor = Color.FromArgb(226, 232, 240);
                        g.EnableHeadersVisualStyles = false;
                        g.ColumnHeadersDefaultCellStyle.BackColor = Navy;
                        g.ColumnHeadersDefaultCellStyle.ForeColor = Color.White;
                        g.ColumnHeadersDefaultCellStyle.Font = new Font("Segoe UI", 10F, FontStyle.Bold);
                        g.ColumnHeadersHeight = 38;
                        g.RowTemplate.Height = 34;
                        g.RowHeadersVisible = false;
                        g.DefaultCellStyle.BackColor = Color.White;
                        g.DefaultCellStyle.ForeColor = Ink;
                        g.DefaultCellStyle.SelectionBackColor = Color.FromArgb(205, 235, 235);
                        g.DefaultCellStyle.SelectionForeColor = Ink;
                        g.AlternatingRowsDefaultCellStyle.BackColor = Color.FromArgb(246, 249, 252);
                        break;
                    case Button b:
                        ButtonStyle(b, b.Text.StartsWith("Đăng nhập") || b.Text.StartsWith("Lưu") || b.Text.StartsWith("Xác nhận") || b.Text == "Kết nối");
                        b.MinimumSize = new Size(0, 34);
                        break;
                    case TextBox t: t.BorderStyle = BorderStyle.FixedSingle; break;
                    case ComboBox cb: cb.FlatStyle = FlatStyle.Flat; break;
                    case Label l: l.ForeColor = Ink; break;
                }
                Walk(c);
            }
        }
        Walk(form);
    }
}
