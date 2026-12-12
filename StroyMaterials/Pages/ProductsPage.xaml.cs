using System;
using System.Collections.Generic;
using System.Linq;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Controls.Primitives;
using System.Windows.Input;
using System.Windows.Media;

namespace StroyMaterials.Pages
{
    public partial class ProductsPage : Page
    {
        private const string AllManufacturers = "Все производители";

        // все товары из БД; поиск, сортировка и фильтр работают с этим списком
        private List<Products> _allProducts = new List<Products>();

        // true, когда страница полностью загружена (чтобы фильтры не срабатывали при создании окна)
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

            // при каждом открытии страницы (в том числе после возврата с формы) список обновляется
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

            // Заполняем фильтр производителями и восстанавливаем прежний выбор.
            string selected = ManufacturerFilter.SelectedItem as string;
            List<string> manufacturers = new List<string>();
            manufacturers.Add(AllManufacturers);
            manufacturers.AddRange(Core.Db.Manufacturers.OrderBy(m => m.ManufacturerName).Select(m => m.ManufacturerName));
            ManufacturerFilter.ItemsSource = manufacturers;
            ManufacturerFilter.SelectedItem = selected != null && manufacturers.Contains(selected) ? selected : AllManufacturers;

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

                // Фильтруем по производителю. Первый пункт показывает все товары.
                if (ManufacturerFilter.SelectedIndex > 0)
                {
                    string manufacturer = (string)ManufacturerFilter.SelectedItem;
                    list = list.Where(p => p.ManufacturerName == manufacturer);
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
                    case 5:
                        list = list.OrderBy(p => p.Discount);
                        break;
                    case 6:
                        list = list.OrderByDescending(p => p.Discount);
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
