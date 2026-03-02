// Views/UsersView.xaml.cs
using System;
using System.Collections.Generic;
using System.Collections.ObjectModel;
using System.ComponentModel;
using System.Data.SqlClient;
using System.Diagnostics;
using System.Globalization;
using System.Linq;
using System.Threading.Tasks;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Data;
using System.Windows.Input;
using System.Windows.Media;

namespace FastDesk.Views
{
    public partial class UsersView : UserControl, INotifyPropertyChanged
    {
        private readonly ObservableCollection<UserOrdersRow> _rows = new ObservableCollection<UserOrdersRow>();

        private bool _isLoading;
        public bool IsLoading
        {
            get => _isLoading;
            set
            {
                if (_isLoading == value) return;
                _isLoading = value;
                OnPropertyChanged(nameof(IsLoading));
            }
        }

        public UsersView()
        {
            InitializeComponent();

            // Loading overlay binding ishlashi uchun
            DataContext = this;

            UsersGrid.ItemsSource = _rows;
            Loaded += UsersView_Loaded;
        }
        private void OrdersGrid_PreviewMouseWheel(object sender, MouseWheelEventArgs e)
        {
            e.Handled = true;

            UsersGrid.RaiseEvent(new MouseWheelEventArgs(e.MouseDevice, e.Timestamp, e.Delta)
            {
                RoutedEvent = UIElement.MouseWheelEvent
            });
        }

        private async void UsersView_Loaded(object sender, RoutedEventArgs e)
        {
            await LoadUsersAsync();
        }

        

        private void CollapseAll_Click(object sender, RoutedEventArgs e)
        {
            foreach (var r in _rows)
                r.IsExpanded = false;
        }

        private async Task LoadUsersAsync()
        {
            if (IsLoading) return;

            try
            {
                IsLoading = true;
                _rows.Clear();

                var cafeCode = (DeviceAccountRepository.GetCafeCode(DeviceInfo.GetDeviceId()) ?? "").Trim();
                if (string.IsNullOrWhiteSpace(cafeCode))
                {
                    if (InfoText != null) InfoText.Text = "CafeCode topilmadi";
                    return;
                }

                // UI qotib qolmasin (DB query background)
                var list = await Task.Run(() => UsersRepository.GetUsersByPhoneWithOrders_Adaptive(cafeCode));

                foreach (var it in list)
                    _rows.Add(it);

                if (InfoText != null) InfoText.Text = "Telefonlar: " + _rows.Count;
            }
            catch (Exception ex)
            {
                MessageBox.Show("UsersView xato:\n" + ex.Message, "Xatolik",
                    MessageBoxButton.OK, MessageBoxImage.Error);
            }
            finally
            {
                IsLoading = false;
            }
        }

        // Qator ustiga bosilganda: och/yop (toggle).
        // Ichki DataGrid (Orders) ustiga bosilganda toggle bo‘lmaydi.
        private void UsersGrid_PreviewMouseLeftButtonDown(object sender, MouseButtonEventArgs e)
        {
            var clickedRow = FindParent<DataGridRow>(e.OriginalSource as DependencyObject);
            if (clickedRow == null) return;

            // ichki DataGrid bosilgan bo‘lsa — qaytamiz
            var innerGrid = FindParent<DataGrid>(e.OriginalSource as DependencyObject);
            if (innerGrid != null && innerGrid != UsersGrid) return;

            var item = clickedRow.Item as UserOrdersRow;
            if (item == null) return;

            // faqat bitta row ochiq tursin
            foreach (var r in _rows)
                if (!ReferenceEquals(r, item) && r.IsExpanded)
                    r.IsExpanded = false;

            item.IsExpanded = !item.IsExpanded;

            if (item.IsExpanded)
            {
                UsersGrid.SelectedItem = item;   // ochish
            }
            else
            {
                UsersGrid.SelectedItem = null;   // yopish
            }


            e.Handled = true;
        }

        private static T FindParent<T>(DependencyObject obj) where T : DependencyObject
        {
            while (obj != null)
            {
                if (obj is T t) return t;
                obj = VisualTreeHelper.GetParent(obj);
            }
            return null;
        }

        public event PropertyChangedEventHandler PropertyChanged;
        private void OnPropertyChanged(string name)
            => PropertyChanged?.Invoke(this, new PropertyChangedEventArgs(name));
    }

    // ====== MODELS ======

    public class UserOrdersRow : INotifyPropertyChanged
    {
        public string Phone { get; set; }
        public int TotalOrders { get; set; }
        public string WaitTimeText { get; set; }
        public string PreviewText { get; set; }
        public ObservableCollection<UserOrderItem> Orders { get; set; }

        private bool _isExpanded;
        public bool IsExpanded
        {
            get => _isExpanded;
            set
            {
                if (_isExpanded == value) return;
                _isExpanded = value;
                OnPropertyChanged(nameof(IsExpanded));
            }
        }

        public UserOrdersRow()
        {
            Phone = "";
            WaitTimeText = "";
            PreviewText = "";
            Orders = new ObservableCollection<UserOrderItem>();
        }

        public event PropertyChangedEventHandler PropertyChanged;
        private void OnPropertyChanged(string name)
            => PropertyChanged?.Invoke(this, new PropertyChangedEventArgs(name));
    }

    public class UserOrderItem
    {
        public int OrderId { get; set; }
        public string Status { get; set; }
        public string CreatedAt { get; set; }
        public string ElapsedText { get; set; }

        public UserOrderItem()
        {
            Status = "";
            CreatedAt = "";
            ElapsedText = "";
        }
    }

    // ====== CONVERTERS ======

    // Status badge ranglari
    public class StatusToBrushConverter : IValueConverter
    {
        private static readonly Brush Pending = new SolidColorBrush(Color.FromRgb(255, 184, 77));
        private static readonly Brush Accepted = new SolidColorBrush(Color.FromRgb(54, 162, 235));
        private static readonly Brush Processing = new SolidColorBrush(Color.FromRgb(124, 92, 255));
        private static readonly Brush Ready = new SolidColorBrush(Color.FromRgb(66, 211, 146));
        private static readonly Brush Canceled = new SolidColorBrush(Color.FromRgb(255, 99, 132));
        private static readonly Brush Other = new SolidColorBrush(Color.FromRgb(120, 140, 190));

        public object Convert(object value, Type targetType, object parameter, CultureInfo culture)
        {
            var s = (value as string ?? "").Trim().ToLowerInvariant();

            if (s == "pending") return Pending;
            if (s == "accepted") return Accepted;
            if (s == "processing") return Processing;
            if (s == "ready") return Ready;
            if (s == "canceled" || s == "cancelled") return Canceled;

            return Other;
        }

        public object ConvertBack(object value, Type targetType, object parameter, CultureInfo culture)
            => throw new NotImplementedException();
    }

    // Chevron (IsExpanded -> ▾ / ▸)
    public class ExpandChevronConverter : IValueConverter
    {
        public object Convert(object value, Type targetType, object parameter, CultureInfo culture)
        {
            var expanded = value is bool b && b;
            return expanded ? "▾" : "▸";
        }

        public object ConvertBack(object value, Type targetType, object parameter, CultureInfo culture)
            => throw new NotImplementedException();
    }

    // ====== REPOSITORY ======

    public static class UsersRepository
    {
        public static List<UserOrdersRow> GetUsersByPhoneWithOrders_Adaptive(string cafeKey)
        {
            try
            {
                return GetUsersByPhoneWithOrders_ByCafeColumn(cafeKey, "CafeCode");
            }
            catch (SqlException ex)
            {
                if (ex.Number == 207) // Invalid column name
                {
                    Debug.WriteLine("UsersRepository: CafeCode yo‘q, CafeId bilan. MSG=" + ex.Message);
                    return GetUsersByPhoneWithOrders_ByCafeColumn(cafeKey, "CafeId");
                }
                throw;
            }
        }

        private static List<UserOrdersRow> GetUsersByPhoneWithOrders_ByCafeColumn(string cafeKey, string cafeColumn)
        {
            var sql = @"
SELECT
    Id,
    Phone,
    [" + cafeColumn + @"] AS CafeKey,
    [Status],
    CreatedAt,
    AcceptedAt,
    ReadyAt,
    CanceledAt
FROM dbo.Orders
WHERE [" + cafeColumn + @"] = @CafeKey
ORDER BY CreatedAt DESC;";

            var all = new List<OrderRow>();

            using (var con = new SqlConnection(AppConfig.ConnectionString))
            using (var cmd = new SqlCommand(sql, con))
            {
                cmd.Parameters.AddWithValue("@CafeKey", cafeKey ?? "");
                con.Open();

                using (var r = cmd.ExecuteReader())
                {
                    while (r.Read())
                    {
                        all.Add(new OrderRow
                        {
                            Id = Convert.ToInt32(r["Id"]),
                            Phone = Convert.ToString(r["Phone"]) ?? "",
                            Status = Convert.ToString(r["Status"]) ?? "",
                            CreatedAt = Convert.ToDateTime(r["CreatedAt"]),
                            ReadyAt = r["ReadyAt"] == DBNull.Value ? (DateTime?)null : Convert.ToDateTime(r["ReadyAt"]),
                            CanceledAt = r["CanceledAt"] == DBNull.Value ? (DateTime?)null : Convert.ToDateTime(r["CanceledAt"]),
                        });
                    }
                }
            }

            var grouped = all
                .Where(x => !string.IsNullOrWhiteSpace(x.Phone))
                .GroupBy(x => x.Phone.Trim())
                .Select(g =>
                {
                    // per order elapsed
                    var perOrder = g.Select(x =>
                    {
                        var end = x.ReadyAt ?? x.CanceledAt ?? DateTime.UtcNow;
                        var elapsed = end - x.CreatedAt;
                        if (elapsed.TotalSeconds < 0) elapsed = TimeSpan.Zero;

                        return new PerOrderRow
                        {
                            Id = x.Id,
                            Status = x.Status,
                            CreatedAt = x.CreatedAt,
                            Elapsed = elapsed
                        };
                    }).ToList();

                    var totalElapsed = TimeSpan.FromSeconds(perOrder.Sum(p => p.Elapsed.TotalSeconds));

                    // Preview: faqat 1 ta so‘nggi order
                    var last = perOrder.OrderByDescending(x => x.CreatedAt).FirstOrDefault();
                    var preview = "";
                    if (last != null)
                    {
                        var time = last.CreatedAt.ToLocalTime().ToString("yyyy-MM-dd HH:mm");
                        preview = "So‘nggi: #" + last.Id + " • " + last.Status + " • " + time;
                    }

                    var row = new UserOrdersRow
                    {
                        Phone = g.Key,
                        TotalOrders = g.Count(),
                        WaitTimeText = FormatUzDuration(totalElapsed),
                        PreviewText = preview,
                        IsExpanded = false
                    };

                    foreach (var o in perOrder.OrderByDescending(x => x.CreatedAt))
                    {
                        row.Orders.Add(new UserOrderItem
                        {
                            OrderId = o.Id,
                            Status = o.Status,
                            CreatedAt = o.CreatedAt.ToLocalTime().ToString("yyyy-MM-dd HH:mm"),
                            ElapsedText = FormatUzDuration(o.Elapsed)
                        });
                    }

                    return row;
                })
                .OrderByDescending(x => x.TotalOrders)
                .ThenBy(x => x.Phone)
                .ToList();

            return grouped;
        }

        private class OrderRow
        {
            public int Id;
            public string Phone;
            public string Status;
            public DateTime CreatedAt;
            public DateTime? ReadyAt;
            public DateTime? CanceledAt;
        }

        private class PerOrderRow
        {
            public int Id;
            public string Status;
            public DateTime CreatedAt;
            public TimeSpan Elapsed;
        }

        private static string FormatUzDuration(TimeSpan ts)
        {
            if (ts.TotalSeconds < 0) ts = TimeSpan.Zero;

            var totalMinutes = (int)ts.TotalMinutes;
            var hours = totalMinutes / 60;
            var minutes = totalMinutes % 60;
            var seconds = ts.Seconds;

            if (hours > 0)
                return hours + " soat " + minutes + " daqiqa " + seconds + " soniya";

            return minutes + " daqiqa " + seconds + " soniya";
        }

    }

}
