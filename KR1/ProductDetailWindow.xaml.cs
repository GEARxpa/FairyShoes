using System.Linq;
using System.Windows;
using System.Windows.Controls;

namespace KR1
{
    public partial class ProductDetailWindow : Window
    {
        private Products _currentProduct;

        public ProductDetailWindow(Products product)
        {
            InitializeComponent();
            _currentProduct = product;
            DataContext = _currentProduct;

            // В ComboBox показываем ТОЛЬКО те размеры, где есть остаток > 0
            // Локальная переменная availableSizes (с маленькой буквы)
            var availableSizes = _currentProduct.ProductItems
                .Where(pi => pi.QuantityInStock > 0)
                .ToList();

            SizeBox.ItemsSource = availableSizes;

            if (availableSizes.Count > 0)
                SizeBox.SelectedIndex = 0;
            else
            {
                SizeBox.Text = "Нет в наличии";
                SizeBox.IsEnabled = false;
                QuantityBox.IsEnabled = false;
            }

            // Скрываем панель заказа для неавторизованных (гостей)
            if (Application.Current.Properties["CurrentUser"] == null)
            {
                OrderPanel.Visibility = Visibility.Collapsed;
            }
        }

        private void AddToCart_Click(object sender, RoutedEventArgs e)
        {
            // Локальная переменная selectedItem (с маленькой буквы)
            var selectedItem = SizeBox.SelectedItem as ProductItems;
            if (selectedItem == null)
            {
                MessageBox.Show("Выберите размер товара.", "Ошибка", MessageBoxButton.OK, MessageBoxImage.Warning);
                return;
            }

            // Локальная переменная qty (с маленькой буквы)
            if (!int.TryParse(QuantityBox.Text, out int qty) || qty <= 0)
            {
                MessageBox.Show("Введите корректное количество (целое число больше 0).", "Ошибка", MessageBoxButton.OK, MessageBoxImage.Warning);
                return;
            }

            if (qty > selectedItem.QuantityInStock)
            {
                MessageBox.Show($"На складе только {selectedItem.QuantityInStock} пар этого размера.", "Ошибка", MessageBoxButton.OK, MessageBoxImage.Warning);
                return;
            }

            // Локальная переменная existing (с маленькой буквы)
            var existing = ShoesPage.Cart.FirstOrDefault(c => c.PositionID == selectedItem.PositionID);
            if (existing != null)
            {
                existing.Quantity += qty;
            }
            else
            {
                ShoesPage.Cart.Add(new OrderProducts
                {
                    PositionID = selectedItem.PositionID,
                    ProductItems = selectedItem,
                    Quantity = qty
                });
            }

            MessageBox.Show("Товар успешно добавлен в заказ!", "Успех", MessageBoxButton.OK, MessageBoxImage.Information);
            this.Close(); // Закрываем окно
        }

        private void Close_Click(object sender, RoutedEventArgs e)
        {
            this.Close();
        }
    }
}
