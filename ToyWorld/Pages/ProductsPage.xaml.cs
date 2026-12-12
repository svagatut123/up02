using System;
using System.Collections.Generic;
using System.Linq;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Controls.Primitives;
using System.Windows.Input;
using System.Windows.Media;

namespace ToyWorld.Pages
{
    public partial class ProductsPage : Page
    {
        private const string AllSuppliers = "Все поставщики";

        private List<Products> _allProducts = new List<Products>();

        // true, когда страница полностью загружена
        private bool _isReady;

        public Visibility AdminVisibility
        {
            get
            {
                return Core.IsAdmin ? Visibility.Visible : Visibility.Collapsed;
            }
        }

        public ProductsPage()
        {
            InitializeComponent();

            // Поиск, сортировка, фильтрация и работа с заказами доступны менеджеру и администратору
            ToolPanel.Visibility = Core.IsStaff ? Visibility.Visible : Visibility.Collapsed;
            OrdersButton.Visibility = Core.IsStaff ? Visibility.Visible : Visibility.Collapsed;
            AddButton.Visibility = Core.IsAdmin ? Visibility.Visible : Visibility.Collapsed;

            // при каждом открытии страницы список обновляется
            Loaded += (s, e) => LoadProducts();
        }

        private void LoadProducts()
        {
            _isReady = false;
            try
            {
                _allProducts = Core.Db.Products.OrderBy(p => p.ProductId).ToList();
            }
            catch (Exception ex)
            {
                Core.DatabaseError(ex);
                return;
            }

            if (!Core.IsStaff)
            {
                _isReady = true;
                ApplyFilters();
                return;
            }

            string selected = SupplierFilter.SelectedItem as string;
            List<string> suppliers = new List<string>();
            suppliers.Add(AllSuppliers);
            suppliers.AddRange(Core.Db.Suppliers.OrderBy(s => s.SupplierName).Select(s => s.SupplierName));
            SupplierFilter.ItemsSource = suppliers;
            SupplierFilter.SelectedItem = selected != null && suppliers.Contains(selected) ? selected : AllSuppliers;

            _isReady = true;
            ApplyFilters();
        }

        private void ApplyFilters()
        {
            if (!_isReady)
            {
                return;
            }

            IEnumerable<Products> list = _allProducts;

            if (Core.IsStaff)
            {
                // поиск: каждое слово запроса должно встретиться хотя бы в одном текстовом поле товара
                string[] words = SearchBox.Text.ToLower().Split(new[] { ' ' }, StringSplitOptions.RemoveEmptyEntries);
                list = list.Where(p => words.All(w => p.SearchText.Contains(w)));

                if (SupplierFilter.SelectedIndex > 0)
                {
                    string supplier = (string)SupplierFilter.SelectedItem;
                    list = list.Where(p => p.SupplierName == supplier);
                }

                switch (SortBox.SelectedIndex)
                {
                    case 1:
                        list = list.OrderBy(p => p.Quantity);
                        break;
                    case 2:
                        list = list.OrderByDescending(p => p.Quantity);
                        break;
                    case 3:
                        list = list.OrderBy(p => p.Price);
                        break;
                    case 4:
                        list = list.OrderByDescending(p => p.Price);
                        break;
                }
            }

            List<Products> result = list.ToList();
            ProductList.ItemsSource = result;
            EmptyText.Visibility = result.Count == 0 ? Visibility.Visible : Visibility.Collapsed;
        }

        private void Filters_Changed(object sender, EventArgs e)
        {
            ApplyFilters();
        }

        private void ProductList_PreviewMouseLeftButtonUp(object sender, MouseButtonEventArgs e)
        {
            if (!Core.IsAdmin)
            {
                return;
            }

            DependencyObject source = e.OriginalSource as DependencyObject;

            if (FindParent<ButtonBase>(source) != null)
            {
                return;
            }

            ListBoxItem item = FindParent<ListBoxItem>(source);

            if (item == null)
            {
                return;
            }

            Products product = item.DataContext as Products;

            if (product != null)
            {
                NavigationService.Navigate(new ProductEditPage(product));
            }
        }

        private static T FindParent<T>(DependencyObject element) where T : DependencyObject
        {
            while (element != null)
            {
                T found = element as T;

                if (found != null)
                {
                    return found;
                }

                // у Run и других "элементов содержимого" нет визуального родителя - берём логического
                if (element is Visual)
                {
                    element = VisualTreeHelper.GetParent(element);
                }
                else
                {
                    element = LogicalTreeHelper.GetParent(element);
                }
            }

            return null;
        }

        private void AddButton_Click(object sender, RoutedEventArgs e)
        {
            if (Core.IsAdmin)
                NavigationService.Navigate(new ProductEditPage(null));
        }

        private void OrdersButton_Click(object sender, RoutedEventArgs e)
        {
            if (Core.IsStaff)
                NavigationService.Navigate(new OrdersPage());
        }

        private void DeleteButton_Click(object sender, RoutedEventArgs e)
        {
            Products product = (sender as Button).DataContext as Products;

            if (!Core.IsAdmin || product == null)
            {
                return;
            }

            int productId = product.ProductId;

            if (Core.Db.OrderItems.Any(i => i.ProductId == productId))
            {
                Core.Warning("Товар «" + product.ProductName + "» нельзя удалить: он присутствует в заказе.\n" +
                             "Сначала удалите или измените заказ, в котором он указан.");
                return;
            }

            if (!Core.Confirm("Удалить товар «" + product.ProductName + "»?\nЭто действие необратимо."))
            {
                return;
            }

            string photo = product.Photo;
            Core.Db.Products.Remove(product);

            if (Core.Save())
            {
                LoadProducts();
                Core.DeletePhoto(photo);
                Core.Info("Товар удалён.");
            }
        }
    }
}
