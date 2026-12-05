using System;
using System.Collections.ObjectModel;
using System.Data.Entity;
using System.Linq;
using System.Windows;
using System.Windows.Controls;

namespace KR1
{
    public partial class OrdersPage : Page
    {
        private Orders _editing;
        private ObservableCollection<OrderProducts> _lines;
        private bool _isNewOrder;

        public OrdersPage()
        {
            InitializeComponent();
            LoadLists();
            RefreshOrders();
            New_Click(null, null);
        }

        public Users CurrentUser => Application.Current.Properties["CurrentUser"] as Users;

        private void LoadLists()
        {
            var context = YakovlevShoesEntities.GetContext();
            PositionBox.ItemsSource = context.ProductItems
                .Include(pi => pi.Products)
                .Include(pi => pi.Sizes)
                .ToList();

            var role = CurrentUser?.Roles?.RoleName;
            if (role == "Менеджер" || role == "Администратор")
            {
                ClientBox.ItemsSource = context.Users.ToList();
                DeleteBtn.Visibility = Visibility.Visible;
            }
            else
            {
                ClientBox.ItemsSource = new[] { CurrentUser };
                DeleteBtn.Visibility = Visibility.Collapsed;
            }
        }

        private void RefreshOrders()
        {
            var context = YakovlevShoesEntities.GetContext();
            var orders = context.Orders
                .Include(o => o.Users)
                .Include(o => o.OrderProducts.Select(op => op.ProductItems.Products))
                .Include(o => o.OrderProducts.Select(op => op.ProductItems.Sizes))
                .ToList();

            var role = CurrentUser?.Roles?.RoleName;
            if (role == "Авторизованный пользователь")
                orders = orders.Where(o => o.ClientID == CurrentUser.UserID).ToList();

            OrdersList.ItemsSource = orders;
        }

        private void OrdersList_SelectionChanged(object sender, SelectionChangedEventArgs e)
        {
            if (OrdersList.SelectedItem is Orders order)
            {
                _isNewOrder = false;
                StartEdit(order);
            }
        }

        private void New_Click(object sender, RoutedEventArgs e)
        {
            if (CurrentUser == null)
            {
                MessageBox.Show("Требуется авторизация");
                return;
            }

            OrdersList.SelectedItem = null;
            _isNewOrder = true;
            var order = new Orders
            {
                OrderDate = DateTime.Now.ToString("dd.MM.yyyy"),
                ClientID = CurrentUser.UserID
            };
            StartEdit(order);
        }

        private void StartEdit(Orders order)
        {
            _editing = order;
            bool isNew = _isNewOrder;
            var role = CurrentUser?.Roles?.RoleName;
            bool isAuthUser = role == "Авторизованный пользователь";
            bool isAdmin = role == "Администратор";

            if (isNew)
                _lines = new ObservableCollection<OrderProducts>(ShoesPage.Cart);
            else
                _lines = new ObservableCollection<OrderProducts>(_editing.OrderProducts);

            LinesGrid.ItemsSource = _lines;

            bool canSave = isNew || isAdmin;

            ModeTitle.Text = isNew ? "Новый заказ" : $"Заказ №{order.OrderID}";

            DateBox.SelectedDate = DateTime.TryParse(order.OrderDate, out var d) ? d : DateTime.Now;
            DateBox.IsEnabled = canSave && !isAuthUser;

            ClientBox.SelectedValue = isNew ? CurrentUser.UserID : order.ClientID;
            ClientBox.IsEnabled = isNew && !isAuthUser;

            if (isAuthUser)
            {
                AddPositionPanel.Visibility = Visibility.Collapsed;
            }
            else
            {
                AddPositionPanel.Visibility = Visibility.Visible;
                PositionBox.IsEnabled = isNew;
                AddBtn.IsEnabled = isNew;
            }

            RemoveBtn.IsEnabled = canSave;
            LinesGrid.IsReadOnly = !isNew;
            SaveBtn.Visibility = canSave ? Visibility.Visible : Visibility.Collapsed;

            RefreshTotal();
        }

        private void Cancel_Click(object sender, RoutedEventArgs e)
        {
            if (_editing != null && _isNewOrder)
            {
                ShoesPage.Cart.Clear();
            }
            ClearForm();
        }

        private void ClearForm()
        {
            _editing = null;
            _lines = null;
            _isNewOrder = false;
            OrdersList.SelectedItem = null;
            ModeTitle.Text = "";
            DateBox.SelectedDate = null;
            ClientBox.SelectedItem = null;
            LinesGrid.ItemsSource = null;
            TotalText.Text = "";
        }

        private void AddLine_Click(object sender, RoutedEventArgs e)
        {
            if (_editing == null || !_isNewOrder) return;

            var pos = PositionBox.SelectedItem as ProductItems;
            if (pos == null) return;

            var existing = _lines.FirstOrDefault(l => l.PositionID == pos.PositionID);
            if (existing != null)
            {
                existing.Quantity++;
                RefreshTotal();
                LinesGrid.Items.Refresh();
                return;
            }

            var newLine = new OrderProducts
            {
                PositionID = pos.PositionID,
                ProductItems = pos,
                Quantity = 1
            };

            _lines.Add(newLine);
            ShoesPage.Cart.Add(newLine);

            RefreshTotal();
        }

        private void RemoveLine_Click(object sender, RoutedEventArgs e)
        {
            if (LinesGrid.SelectedItem is OrderProducts line)
            {
                _lines.Remove(line);
                if (_editing != null && _isNewOrder)
                    ShoesPage.Cart.Remove(line);

                RefreshTotal();
            }
        }

        private void LinesGrid_CellEditEnding(object sender, DataGridCellEditEndingEventArgs e)
        {
            Dispatcher.BeginInvoke(new Action(() =>
            {
                if (e.Row.Item is OrderProducts editedLine && editedLine.Quantity <= 0)
                {
                    _lines.Remove(editedLine);
                    if (_editing != null && _isNewOrder)
                        ShoesPage.Cart.Remove(editedLine);
                }
                RefreshTotal();
            }));
        }

        private void RefreshTotal()
        {
            if (_lines == null) return;
            decimal sum = _lines.Sum(l =>
                l.Quantity * (decimal)(l.ProductItems?.Products?.DiscountedPrice ?? l.ProductItems?.Products?.ProductCost ?? 0));
            TotalText.Text = $"Итого: {sum:N2} ₽";
        }

        private void Save_Click(object sender, RoutedEventArgs e)
        {
            if (_editing == null) return;
            LinesGrid.CommitEdit(DataGridEditingUnit.Row, true);

            if (ClientBox.SelectedValue == null)
            {
                MessageBox.Show("Выберите клиента");
                return;
            }
            if (_lines.Count == 0)
            {
                MessageBox.Show("Добавьте позиции");
                return;
            }

            _editing.OrderDate = DateBox.SelectedDate?.ToString("dd.MM.yyyy")
                                 ?? DateTime.Now.ToString("dd.MM.yyyy");
            _editing.ClientID = (int)ClientBox.SelectedValue;

            foreach (var l in _editing.OrderProducts.Where(l => !_lines.Contains(l)).ToList())
                _editing.OrderProducts.Remove(l);

            foreach (var l in _lines.Where(l => !_editing.OrderProducts.Contains(l)))
                _editing.OrderProducts.Add(l);

            var context = YakovlevShoesEntities.GetContext();
            if (_isNewOrder)
            {
                int maxId = context.Orders.Any() ? context.Orders.Max(o => o.OrderID) : 0;
                _editing.OrderID = maxId + 1;
                context.Orders.Add(_editing);
            }

            try
            {
                context.SaveChanges();
                MessageBox.Show("Заказ успешно сохранён");

                if (_isNewOrder && ShoesPage.Cart != null)
                    ShoesPage.Cart.Clear();

                RefreshOrders();
                ClearForm();
            }
            catch (Exception ex)
            {
                MessageBox.Show("Ошибка: " + (ex.InnerException?.InnerException?.Message ?? ex.Message));
            }
        }

        private void Delete_Click(object sender, RoutedEventArgs e)
        {
            var role = CurrentUser?.Roles?.RoleName;
            if (role != "Менеджер" && role != "Администратор")
            {
                MessageBox.Show("Нет прав");
                return;
            }

            var order = OrdersList.SelectedItem as Orders;
            if (order == null) return;
            if (MessageBox.Show("Удалить заказ?", "Подтверждение",
                    MessageBoxButton.YesNo) != MessageBoxResult.Yes) return;
            var context = YakovlevShoesEntities.GetContext();
            context.Orders.Remove(order);
            context.SaveChanges();
            RefreshOrders();
            ClearForm();
        }
    }
}
