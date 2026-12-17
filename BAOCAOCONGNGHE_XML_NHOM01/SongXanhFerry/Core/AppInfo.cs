namespace SongXanhFerry.Core
{
    /// <summary>Thông tin chung của ứng dụng (tên thương hiệu, sinh viên, ...). Đổi tên thương hiệu tại đây.</summary>
    public static class AppInfo
    {
        public const string Brand = "Sóng Xanh Ferry";
        public const string Slogan = "Vận tải hành khách đường thủy nội địa";
        public const string AppName = "Hệ thống quản lý dịch vụ vận tải hành khách đường thủy nội địa";
        public const string Hotline = "1900 6868";
        public const string Student = "Lê Vinh";
        public const string StudentId = "2415053122148";
        public const string ClassName = "126TCNX02";
        public const string Lecturer = "Huỳnh Nhật Nam";

        /// <summary>Đóng bán vé trước giờ khởi hành bao nhiêu phút.</summary>
        public const int CloseMinutes = 30;
        /// <summary>Chỉ được hủy vé trước giờ khởi hành ít nhất bao nhiêu phút.</summary>
        public const int CancelMinutes = 120;
        /// <summary>Số ghế tối đa cho một lần đặt.</summary>
        public const int MaxSeats = 8;
    }
}
