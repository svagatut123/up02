using System;
using System.Collections.Generic;
using System.Linq;
using System.Windows;
using System.Windows.Controls;

namespace StroyMaterials.Pages
{
    public partial class OrderEditPage : Page
    {
        private readonly Orders _order;
        private readonly bool _isNew;

        // order — Редактируемый заказ или null, если заказ добавляется.
        public OrderEditPage(Orders order)
        {
            InitializeComponent();

            _isNew = order == null;
            _order = order ?? new Orders();
            Title = _isNew ? "Добавление заказа" : "Редактирование заказа";

            StatusBox.ItemsSource = Core.Db.Statuses.OrderBy(s => s.StatusId).ToList();
            PickupBox.ItemsSource = Core.Db.PickupPoints.OrderBy(p => p.PickupPointId).ToList();

            if (_isNew)
            {
                return;
            }

            // при редактировании все поля заполняются данными из БД
            ArticleBox.Text = _order.ArticleText;
            StatusBox.SelectedItem = Core.Db.Statuses.Find(_order.StatusId);
            PickupBox.SelectedItem = Core.Db.PickupPoints.Find(_order.PickupPointId);
            OrderDatePicker.SelectedDate = _order.OrderDate;
            DeliveryDatePicker.SelectedDate = _order.DeliveryDate;
        }

        // Текст ошибки или null, если строка корректна.
        private static string ParseItems(string text, Dictionary<int, int> items)
        {
            string[] parts = text.Split(',').Select(p => p.Trim()).ToArray();

            if (text.Trim().Length == 0 || parts.Length % 2 != 0)
            {
                return "артикул заполнен неверно: укажите пары «артикул, количество» через запятую";
            }

            for (int i = 0; i < parts.Length; i += 2)
            {
                string article = parts[i];
                int quantity;

                if (!int.TryParse(parts[i + 1], out quantity) || quantity <= 0)
                {
                    return "количество для артикула «" + article + "» должно быть целым числом больше 0";
                }

                Products product = Core.Db.Products.FirstOrDefault(p => p.Article == article);

                if (product == null)
                {
                    return "товар с артикулом «" + article + "» не найден";
                }

                if (items.ContainsKey(product.ProductId))
                {
                    return "артикул «" + article + "» указан в заказе дважды";
                }

                items.Add(product.ProductId, quantity);
            }

            return null;
        }

        private void SaveButton_Click(object sender, RoutedEventArgs e)
        {
            if (!Core.IsAdmin)
                return;

            List<string> errors = new List<string>();
            Dictionary<int, int> items = new Dictionary<int, int>();

            string itemsError = ParseItems(ArticleBox.Text, items);

            if (itemsError != null)
            {
                errors.Add(itemsError);
            }

            if (StatusBox.SelectedItem == null)
            {
                errors.Add("выберите статус заказа");
            }

            if (PickupBox.SelectedItem == null)
            {
                errors.Add("выберите адрес пункта выдачи");
            }

            DateTime? orderDate = OrderDatePicker.SelectedDate;
            DateTime? deliveryDate = DeliveryDatePicker.SelectedDate;

            if (orderDate == null)
            {
                errors.Add("укажите дату заказа");
            }

            if (deliveryDate == null)
            {
                errors.Add("укажите дату выдачи");
            }

            if (orderDate != null && deliveryDate != null && deliveryDate < orderDate)
            {
                errors.Add("дата выдачи не может быть раньше даты заказа");
            }

            if (errors.Count > 0)
            {
                Core.Error("Заказ не сохранён. Исправьте данные:\n- " + string.Join("\n- ", errors));
                return;
            }

            Orders order = _isNew ? new Orders() : _order;
            List<OrderItems> oldItems = _isNew
                ? new List<OrderItems>()
                : Core.Db.OrderItems.Where(i => i.OrderId == order.OrderId).ToList();

            order.OrderDate = orderDate.Value;
            order.DeliveryDate = deliveryDate.Value;
            order.StatusId = (int)StatusBox.SelectedValue;
            order.PickupPointId = (int)PickupBox.SelectedValue;

            if (_isNew)
                Core.Db.Orders.Add(order);

            foreach (OrderItems oldItem in oldItems)
            {
                if (items.TryGetValue(oldItem.ProductId, out int quantity))
                    oldItem.Quantity = quantity;
                else
                    Core.Db.OrderItems.Remove(oldItem);
            }

            // Связь с объектом заказа позволяет сохранить заказ и его состав за один вызов SaveChanges.
            foreach (KeyValuePair<int, int> pair in items)
            {
                if (oldItems.All(i => i.ProductId != pair.Key))
                {
                    Core.Db.OrderItems.Add(new OrderItems
                    {
                        Orders = order,
                        ProductId = pair.Key,
                        Quantity = pair.Value
                    });
                }
            }

            if (Core.Save())
            {
                Core.Info("Заказ сохранён.");
                NavigationService.GoBack();
            }
        }

        private void CancelButton_Click(object sender, RoutedEventArgs e)
        {
            NavigationService.GoBack();
        }
    }
}
