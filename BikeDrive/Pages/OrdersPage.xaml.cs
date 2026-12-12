using System.Collections.Generic;
using System.Linq;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Controls.Primitives;
using System.Windows.Input;
using System.Windows.Media;

namespace BikeDrive.Pages
{
    // Список заказов (менеджер и администратор). Добавлять, изменять и удалять заказы может только администратор.
    public partial class OrdersPage : Page
    {
        // Нужен для привязки в XAML: кнопка "Удалить" видна только администратору.
        public Visibility AdminVisibility
        {
            get
            {
                return Core.IsAdmin ? Visibility.Visible : Visibility.Collapsed;
            }
        }

        public OrdersPage()
        {
            InitializeComponent();
            AddButton.Visibility = Core.IsAdmin ? Visibility.Visible : Visibility.Collapsed;

            // список обновляется при каждом открытии страницы (в том числе после возврата с формы заказа)
            Loaded += (s, e) => LoadOrders();
        }

        private void LoadOrders()
        {
            List<Orders> orders = Core.Db.Orders.OrderBy(o => o.OrderId).ToList();
            OrderList.ItemsSource = orders;
            EmptyText.Visibility = orders.Count == 0 ? Visibility.Visible : Visibility.Collapsed;
        }

        // Администратор: клик по заказу открывает форму редактирования.
        private void OrderList_PreviewMouseLeftButtonUp(object sender, MouseButtonEventArgs e)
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

            Orders order = item.DataContext as Orders;

            if (order != null)
            {
                NavigationService.Navigate(new OrderEditPage(order));
            }
        }

        // Идёт вверх по дереву элементов и ищет родителя нужного типа.
        private static T FindParent<T>(DependencyObject element) where T : DependencyObject
        {
            while (element != null)
            {
                T found = element as T;

                if (found != null)
                {
                    return found;
                }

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
            NavigationService.Navigate(new OrderEditPage(null));
        }

        // Удаление заказа администратором вместе с его составом.
        private void DeleteButton_Click(object sender, RoutedEventArgs e)
        {
            Orders order = (sender as Button).DataContext as Orders;

            if (order == null)
            {
                return;
            }

            if (!Core.Confirm("Удалить заказ №" + order.OrderId + "?\nЭто действие необратимо."))
            {
                return;
            }

            int orderId = order.OrderId;

            foreach (OrderItems item in Core.Db.OrderItems.Where(i => i.OrderId == orderId).ToList())
            {
                Core.Db.OrderItems.Remove(item);
            }

            Core.Db.Orders.Remove(order);

            if (Core.Save())
            {
                Core.Info("Заказ удалён.");
                LoadOrders();
            }
        }
    }
}
