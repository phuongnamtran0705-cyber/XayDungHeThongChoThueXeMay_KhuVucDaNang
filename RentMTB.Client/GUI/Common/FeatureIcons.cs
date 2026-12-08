using System.Drawing.Drawing2D;

namespace RentMTB.Client.GUI.Common;

internal static class FeatureIcons
{
    internal static Bitmap Create(string title)
    {
        string t = title.ToLowerInvariant();
        // Windows system icon font; no external packages or downloads.
        (string glyph, Color color) = t switch
        {
            _ when t.Contains("cứu hộ") => ("\uE90F", Color.FromArgb(215,72,66)),
            _ when t.Contains("thanh toán") || t.Contains("cọc") => ("\uE8C7", Color.FromArgb(195,139,25)),
            _ when t.Contains("đánh giá") => ("\uE734", Color.FromArgb(220,151,26)),
            _ when t.Contains("hợp đồng") => ("\uE8A5", Color.FromArgb(75,99,175)),
            _ when t.Contains("biên bản") || t.Contains("giao / trả") => ("\uE9D5", Color.FromArgb(75,99,175)),
            _ when t.Contains("tìm xe") => ("\uE721", Color.FromArgb(0,117,121)),
            _ when t.Contains("đặt thuê") => ("\uE787", Color.FromArgb(0,117,121)),
            _ when t.Contains("hủy") || t.Contains("từ chối") => ("\uE711", Color.FromArgb(185,63,63)),
            _ when t.Contains("duyệt") || t.Contains("xác nhận") => ("\uE73E", Color.FromArgb(22,130,88)),
            _ when t.Contains("khóa") => ("\uE72E", Color.FromArgb(118,85,166)),
            _ when t.Contains("cửa hàng") => ("\uE719", Color.FromArgb(100,86,176)),
            _ when t.Contains("nhân viên") || t.Contains("tài khoản") => ("\uE716", Color.FromArgb(48,108,181)),
            _ when t.Contains("hồ sơ") => ("\uE77B", Color.FromArgb(48,108,181)),
            _ when t.Contains("xe") => ("\uE804", Color.FromArgb(0,117,121)),
            _ when t.Contains("thêm") || t.Contains("tạo") => ("\uE710", Color.FromArgb(22,130,88)),
            _ when t.Contains("sửa") || t.Contains("cập nhật") => ("\uE70F", Color.FromArgb(48,108,181)),
            _ => ("\uE8A9", Color.FromArgb(48,108,181))
        };
        var image = new Bitmap(68,68);
        using var g = Graphics.FromImage(image);
        g.SmoothingMode = SmoothingMode.AntiAlias;
        g.TextRenderingHint = System.Drawing.Text.TextRenderingHint.AntiAliasGridFit;
        using var shadow = new SolidBrush(Color.FromArgb(24,20,38,60));
        g.FillEllipse(shadow,7,8,56,56);
        using var background = new LinearGradientBrush(new Rectangle(5,3,56,56),Color.FromArgb(245,249,252),Color.FromArgb(222,233,241),45f);
        g.FillEllipse(background,5,3,56,56);
        using var font = new Font("Segoe MDL2 Assets",32,FontStyle.Regular,GraphicsUnit.Pixel);
        using var ink = new SolidBrush(color);
        using var format = new StringFormat { Alignment=StringAlignment.Center, LineAlignment=StringAlignment.Center };
        g.DrawString(glyph,font,ink,new RectangleF(5,3,56,56),format);
        return image;
    }
}
