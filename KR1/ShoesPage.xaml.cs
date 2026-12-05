using System;
using System.Collections.Generic;
using System.Data.Entity;
using System.Linq;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Input;

namespace KR1
{
    public partial class ShoesPage : Page
    {
        public Users CurrentUser => Application.Current.Properties["CurrentUser"] as Users;

        // Свойства пишутся с большой буквы (Cart, CurrentUser) - это стандарт C#
        public static List<OrderProducts> Cart
        {
            get
            {
                var user = Application.Current.Properties["CurrentUser"] as Users;
                int? currentUserId = user?.UserID;
                int? cartOwnerId = Application.Current.Properties["CartOwnerId"] as int?;

                if (currentUserId != cartOwnerId || !Application.Current.Properties.Contains("OrderCart") || Application.Current.Properties["OrderCart"] == null)
                {
                    Application.Current.Properties["CartOwnerId"] = currentUserId;
                    Application.Current.Properties["OrderCart"] = new List<OrderProducts>();
                }
                return (List<OrderProducts>)Application.Current.Properties["OrderCart"];
            }
            set
            {
                var user = Application.Current.Properties["CurrentUser"] as Users;
                Application.Current.Properties["CartOwnerId"] = user?.UserID;
                Application.Current.Properties["OrderCart"] = value;
            }
        }

        public ShoesPage()
        {
            InitializeComponent();
            SortBox.SelectedIndex = 0;
            CategoryBox.SelectedIndex = 0;
            UserInfo();
            UpdateShoes();
            UpdateOrdersButtonText();

            this.IsVisibleChanged += (s, e) => { if ((bool)e.NewValue) { UpdateOrdersButtonText(); UpdateShoes(); } };
        }

        private void UpdateOrdersButtonText()
        {
            if (CurrentUser?.Roles?.RoleName == "Авторизованный пользователь" && Cart.Count > 0)
            {
                int totalItems = Cart.Sum(c => c.Quantity);
                OrdersBtn.Content = $"Заказы ({totalItems})";
            }
            else
            {
                OrdersBtn.Content = "Заказы";
            }
        }

        private void UpdateShoes()
        {
            // Локальные переменные теперь с маленькой буквы: context, currentShoes, search
            var context = YakovlevShoesEntities.GetContext();

            var currentShoes = context.Products
                .Include(p => p.Categories)
                .Include(p => p.SubCategories)
                .Include(p => p.Manufacturers)
                .Include(p => p.ProductItems.Select(pi => pi.Sizes))
                .Include(p => p.ProductItems.Select(pi => pi.OrderProducts.Select(op => op.Orders)))
                .ToList();

            if (SortBox.SelectedIndex == 1) currentShoes = currentShoes.OrderBy(p => p.ProductName).ToList();
            if (SortBox.SelectedIndex == 2) currentShoes = currentShoes.OrderBy(p => p.ProductCost).ToList();
            if (SortBox.SelectedIndex == 3) currentShoes = currentShoes.OrderByDescending(p => p.ProductCost).ToList();

            if (CategoryBox.SelectedIndex == 1) currentShoes = currentShoes.Where(s => s.Categories?.CategoryID == 1).ToList();
            if (CategoryBox.SelectedIndex == 2) currentShoes = currentShoes.Where(s => s.Categories?.CategoryID == 2).ToList();
            if (CategoryBox.SelectedIndex == 3) currentShoes = currentShoes.Where(s => s.Categories?.CategoryID == 3).ToList();

            string search = TBoxSearch.Text.ToLower();
            if (!string.IsNullOrWhiteSpace(search))
            {
                currentShoes = currentShoes.Where(p =>
                    (p.ProductName?.ToLower().Contains(search) ?? false) ||
                    (p.ProductDescription?.ToLower().Contains(search) ?? false) ||
                    (p.Manufacturers?.ManufacturerName?.ToLower().Contains(search) ?? false)
                ).ToList();
            }

            ShoesListView.ItemsSource = currentShoes;
        }

        private void UserInfo()
        {
            if (CurrentUser == null)
            {
                UserName.Text = "Гость";
                UserRole.Text = "Роли нет";
                SSF.Visibility = Visibility.Hidden;
                FirstGrid.Height = new GridLength(0);
                StatisticsBtn.Visibility = Visibility.Hidden;
                OrdersBtn.Visibility = Visibility.Hidden;
            }
            else
            {
                UserName.Text = CurrentUser.FullName;
                UserRole.Text = CurrentUser.Roles?.RoleName ?? "";
                SSF.Visibility = Visibility.Visible;
                OrdersBtn.Visibility = Visibility.Visible;

                string roleName = CurrentUser.Roles?.RoleName;
                StatisticsBtn.Visibility = (roleName == "Менеджер" || roleName == "Администратор")
                    ? Visibility.Visible : Visibility.Hidden;
            }
        }

        private void ShoesListView_MouseDoubleClick(object sender, MouseButtonEventArgs e)
        {
            if (ShoesListView.SelectedItem is Products selectedProduct)
            {
                // Локальная переменная detailWindow с маленькой буквы
                var detailWindow = new ProductDetailWindow(selectedProduct);
                detailWindow.Owner = Window.GetWindow(this);
                detailWindow.ShowDialog();

                UpdateOrdersButtonText();
            }
        }

        private void TBoxSearch_TextChanged(object sender, TextChangedEventArgs e) => UpdateShoes();
        private void SortBox_SelectionChanged(object sender, SelectionChangedEventArgs e) => UpdateShoes();
        private void CategoryBox_SelectionChanged(object sender, SelectionChangedEventArgs e) => UpdateShoes();

        private void Orders_Click(object sender, RoutedEventArgs e)
        {
            if (CurrentUser == null) { MessageBox.Show("Требуется авторизация"); return; }
            Manager.MainFrame.Navigate(new OrdersPage());
        }

        private void StatisticsBtn_Click(object sender, RoutedEventArgs e)
        {
            Manager.MainFrame.Navigate(new AnaliticsPage());
        }
    }
}
