using Microsoft.Win32;
using PdfSharp.Drawing;
using PdfSharp.Pdf;
using System;
using System.Collections.Generic;
using System.Diagnostics;
using System.Linq;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Media;

namespace KR1
{
    public partial class AnaliticsPage : Page // Обратите внимание: имя класса как в XAML (AnaliticsPage)
    {
        private bool _isInitializing = true;

        public AnaliticsPage()
        {
            InitializeComponent();

            // По умолчанию выбираем текущий календарный месяц
            DateTime today = DateTime.Today;
            StartDatePicker.SelectedDate = new DateTime(today.Year, today.Month, 1);
            EndDatePicker.SelectedDate = today;

            _isInitializing = false;
            LoadAnalytics();
        }

        // Изменение периода автоматически обновляет аналитику
        private void DatePicker_SelectedDateChanged(object sender, SelectionChangedEventArgs e)
        {
            if (_isInitializing) return;

            if (!StartDatePicker.SelectedDate.HasValue || !EndDatePicker.SelectedDate.HasValue)
                return;

            DateTime startDate = StartDatePicker.SelectedDate.Value.Date;
            DateTime endDate = EndDatePicker.SelectedDate.Value.Date;

            if (startDate > endDate)
            {
                MessageBox.Show("Дата начала не может быть позже даты окончания.", "Некорректный период",
                    MessageBoxButton.OK, MessageBoxImage.Warning);

                OrdersCountTextBlock.Text = "—";
                SalesTotalTextBlock.Text = "—";
                TopProductsListView.ItemsSource = null;
                return;
            }

            LoadAnalytics();
        }

        // Загрузка и расчёт аналитики
        private void LoadAnalytics()
        {
            if (!StartDatePicker.SelectedDate.HasValue || !EndDatePicker.SelectedDate.HasValue) return;

            DateTime startDate = StartDatePicker.SelectedDate.Value.Date;
            DateTime endDate = EndDatePicker.SelectedDate.Value.Date;
            if (startDate > endDate) return;

            try
            {
                var context = YakovlevShoesEntities.GetContext();

                // Из-за того, что OrderDate - строка, загружаем все заказы в память,
                // чтобы распарсить дату и не упасть на трансляции в SQL.
                var allOrders = context.Orders.ToList();

                // Фильтруем по дате (включительно)
                var filteredOrders = allOrders.Where(o =>
                {
                    if (DateTime.TryParse(o.OrderDate, out DateTime parsedDate))
                        return parsedDate >= startDate && parsedDate <= endDate;
                    return false;
                }).ToList();

                // 1. Общее количество заказов
                int ordersCount = filteredOrders.Count;

                // 2. Общая сумма продаж (используем свойство Total из partial-класса Orders)
                decimal salesTotal = filteredOrders.Sum(o => o.Total);

                // 3. Топ-5 моделей по количеству проданных пар
                var topProducts = filteredOrders
                    .SelectMany(o => o.OrderProducts) // Разворачиваем все строки заказов
                    .GroupBy(op => new
                    {
                        ProductName = op.ProductItems?.Products?.ProductName ?? "Неизвестно",
                        ManufacturerName = op.ProductItems?.Products?.Manufacturers?.ManufacturerName ?? "Неизвестно"
                    })
                    .Select(g => new ProductSalesRow
                    {
                        ProductName = g.Key.ProductName,
                        ManufacturerName = g.Key.ManufacturerName,
                        Quantity = g.Sum(op => op.Quantity)
                    })
                    .OrderByDescending(p => p.Quantity)
                    .Take(5)
                    .ToList();

                // Вывод на экран
                OrdersCountTextBlock.Text = ordersCount.ToString();
                SalesTotalTextBlock.Text = $"{salesTotal:N2} руб.";
                TopProductsListView.ItemsSource = topProducts;
            }
            catch (Exception ex)
            {
                MessageBox.Show("Не удалось загрузить аналитику.\n\n" + ex.Message,
                    "Ошибка", MessageBoxButton.OK, MessageBoxImage.Error);
            }
        }

        // Модель строки таблицы топ-5
        public class ProductSalesRow
        {
            public string ProductName { get; set; }
            public string ManufacturerName { get; set; }
            public int Quantity { get; set; }
        }

        private void ExportPdf_Click(object sender, RoutedEventArgs e)
        {
            if (!StartDatePicker.SelectedDate.HasValue || !EndDatePicker.SelectedDate.HasValue)
            {
                MessageBox.Show("Выберите период для отчёта.");
                return;
            }

            DateTime startDate = StartDatePicker.SelectedDate.Value.Date;
            DateTime endDate = EndDatePicker.SelectedDate.Value.Date;

            if (startDate > endDate)
            {
                MessageBox.Show("Дата начала не может быть позже даты окончания.");
                return;
            }

            SaveFileDialog dialog = new SaveFileDialog
            {
                Filter = "PDF файл (*.pdf)|*.pdf",
                FileName = $"Отчёт_по_продажам_{startDate:dd.MM.yyyy}-{endDate:dd.MM.yyyy}.pdf"
            };

            if (dialog.ShowDialog() != true) return;

            try
            {
                int ordersCount;
                decimal salesTotal;
                List<ProductSalesRow> products;

                // Получаем данные (аналогично LoadAnalytics)
                using (var context = YakovlevShoesEntities.GetContext())
                {
                    var allOrders = context.Orders.ToList();

                    var filteredOrders = allOrders.Where(o =>
                    {
                        if (DateTime.TryParse(o.OrderDate, out DateTime parsedDate))
                            return parsedDate >= startDate && parsedDate <= endDate;
                        return false;
                    }).ToList();

                    ordersCount = filteredOrders.Count;
                    salesTotal = filteredOrders.Sum(o => o.Total);

                    products = filteredOrders
                        .SelectMany(o => o.OrderProducts)
                        .GroupBy(op => new
                        {
                            ProductName = op.ProductItems?.Products?.ProductName ?? "Неизвестно",
                            ManufacturerName = op.ProductItems?.Products?.Manufacturers?.ManufacturerName ?? "Неизвестно"
                        })
                        .Select(g => new ProductSalesRow
                        {
                            ProductName = g.Key.ProductName,
                            ManufacturerName = g.Key.ManufacturerName,
                            Quantity = g.Sum(op => op.Quantity)
                        })
                        .OrderByDescending(p => p.Quantity)
                        .Take(5)
                        .ToList();
                }

                // Создаём PDF
                PdfDocument document = new PdfDocument();
                document.Info.Title = "Отчёт по продажам";

                PdfPage page = document.AddPage();
                page.Size = PdfSharp.PageSize.A4;

                using (XGraphics gfx = XGraphics.FromPdfPage(page))
                {
                    XFont font = new XFont("Arial", 11);
                    XFont titleFont = new XFont("Arial", 16, XFontStyle.Bold);
                    XFont boldFont = new XFont("Arial", 11, XFontStyle.Bold);

                    double y = 45;

                    gfx.DrawString("ОТЧЁТ ПО ПРОДАЖАМ", titleFont, XBrushes.Black,
                        new XRect(40, y, 515, 30), XStringFormats.TopCenter);

                    y += 45;

                    gfx.DrawString($"Период: {startDate:dd.MM.yyyy} — {endDate:dd.MM.yyyy}",
                        font, XBrushes.Black, 40, y);

                    y += 25;

                    gfx.DrawString($"Количество заказов: {ordersCount}",
                        font, XBrushes.Black, 40, y);

                    y += 25;

                    gfx.DrawString($"Сумма продаж: {salesTotal:N2} руб.",
                        font, XBrushes.Black, 40, y);

                    y += 40;

                    gfx.DrawString("ТОП-5 МОДЕЛЕЙ ОБУВИ", boldFont, XBrushes.Black, 40, y);
                    y += 25;

                    // Заголовки таблицы
                    gfx.DrawString("Модель", boldFont, XBrushes.Black,
                        new XRect(40, y, 190, 20), XStringFormats.TopLeft);

                    gfx.DrawString("Производитель", boldFont, XBrushes.Black,
                        new XRect(260, y, 190, 20), XStringFormats.TopLeft);

                    gfx.DrawString("Пар", boldFont, XBrushes.Black,
                        new XRect(455, y, 60, 20), XStringFormats.TopLeft);

                    y += 22;
                    gfx.DrawLine(XPens.Black, 40, y, 515, y); // Линия под заголовками
                    y += 8;

                    foreach (var product in products)
                    {
                        string productName = product.ProductName ?? "";
                        string manufacturerName = product.ManufacturerName ?? "";

                        gfx.DrawString(productName, font, XBrushes.Black,
                            new XRect(40, y, 190, 40), XStringFormats.TopLeft);

                        gfx.DrawString(manufacturerName, font, XBrushes.Black,
                            new XRect(260, y, 175, 40), XStringFormats.TopLeft);

                        gfx.DrawString(product.Quantity.ToString(), font, XBrushes.Black,
                            new XRect(455, y, 60, 20), XStringFormats.TopLeft);

                        y += 35;
                        gfx.DrawLine(XPens.LightGray, 40, y, 515, y);
                        y += 8;
                    }
                }

                document.Save(dialog.FileName);

                MessageBox.Show("PDF-отчёт успешно сохранён!", "Экспорт завершён",
                    MessageBoxButton.OK, MessageBoxImage.Information);

                Process.Start(dialog.FileName);
            }
            catch (Exception ex)
            {
                MessageBox.Show("Ошибка при создании PDF:\n\n" + ex.ToString(),
                    "Подробная информация об ошибке", MessageBoxButton.OK, MessageBoxImage.Error);
            }
        }

    }
}