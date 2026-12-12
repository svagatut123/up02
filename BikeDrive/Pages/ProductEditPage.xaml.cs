using System;
using System.Collections.Generic;
using System.Globalization;
using System.Linq;
using System.Windows;
using System.Windows.Controls;
using Microsoft.Win32;

namespace BikeDrive.Pages
{
    // Форма добавления и редактирования товара (доступна только администратору).
    public partial class ProductEditPage : Page
    {
        private Products _product;
        private bool _isNew;

        // файл, который администратор выбрал на компьютере (null - фото не меняли)
        private string _selectedPhotoFile;

        // product — Редактируемый товар или null, если товар добавляется.
        public ProductEditPage(Products product)
        {
            InitializeComponent();

            _isNew = product == null;
            _product = product ?? new Products();
            Title = _isNew ? "Добавление товара" : "Редактирование товара";

            PriceBox.PreviewTextInput += Core.OnlyDecimal;
            QuantityBox.PreviewTextInput += Core.OnlyDigits;
            DiscountBox.PreviewTextInput += Core.OnlyDigits;

            CategoryBox.ItemsSource = Core.Db.Categories.OrderBy(c => c.CategoryName).ToList();
            ManufacturerBox.ItemsSource = Core.Db.Manufacturers.OrderBy(m => m.ManufacturerName).ToList();
            SupplierBox.ItemsSource = Core.Db.Suppliers.OrderBy(s => s.SupplierName).ToList();

            if (_isNew)
            {
                // ID при добавлении не показывается: он вычисляется автоматически (максимальный + 1)
                IdPanel.Visibility = Visibility.Collapsed;
                PhotoImage.Source = Core.LoadPhoto(null);
                return;
            }

            // при редактировании все поля заполняются данными из БД
            IdBox.Text = _product.ProductId.ToString();
            NameBox.Text = _product.ProductName;
            CategoryBox.SelectedItem = Core.Db.Categories.Find(_product.CategoryId);
            DescriptionBox.Text = _product.Description;
            ManufacturerBox.SelectedItem = Core.Db.Manufacturers.Find(_product.ManufacturerId);
            SupplierBox.SelectedValue = _product.SupplierId;
            PriceBox.Text = _product.Price.ToString("0.##", Core.RuCulture);
            UnitBox.Text = _product.UnitName;
            QuantityBox.Text = _product.Quantity.ToString();
            DiscountBox.Text = _product.Discount.ToString();
            PhotoImage.Source = Core.LoadPhoto(_product.Photo);
        }

        // Выбор нового фото (добавление или замена).
        private void PhotoButton_Click(object sender, RoutedEventArgs e)
        {
            OpenFileDialog dialog = new OpenFileDialog();
            dialog.Title = "Выберите фото товара";
            dialog.Filter = "Изображения (*.jpg;*.jpeg;*.png;*.bmp)|*.jpg;*.jpeg;*.png;*.bmp";

            if (dialog.ShowDialog() != true)
            {
                return;
            }

            try
            {
                PhotoImage.Source = Core.LoadImageFile(dialog.FileName);
                _selectedPhotoFile = dialog.FileName;
            }
            catch (Exception)
            {
                Core.Error("Не удалось открыть выбранный файл как изображение.\nВыберите файл формата JPG, PNG или BMP.");
            }
        }

        // Проверяет поля и сохраняет товар в БД.
        private void SaveButton_Click(object sender, RoutedEventArgs e)
        {
            List<string> errors = new List<string>();

            string name = NameBox.Text.Trim();
            Suppliers supplier = SupplierBox.SelectedItem as Suppliers;
            string unit = UnitBox.Text.Trim();

            if (name.Length == 0)
            {
                errors.Add("введите наименование товара");
            }

            if (CategoryBox.SelectedItem == null)
            {
                errors.Add("выберите категорию товара");
            }

            if (ManufacturerBox.SelectedItem == null)
            {
                errors.Add("выберите производителя");
            }

            if (supplier == null)
            {
                errors.Add("выберите поставщика");
            }

            if (unit.Length == 0)
            {
                errors.Add("введите единицу измерения");
            }

            decimal price;
            string priceText = PriceBox.Text.Trim().Replace('.', ',');

            if (!decimal.TryParse(priceText, NumberStyles.Number, Core.RuCulture, out price) ||
                price < 0 || price > 99999999.99m || Math.Round(price, 2) != price)
            {
                errors.Add("цена должна быть неотрицательным числом, не более двух знаков после запятой");
            }

            int quantity;

            if (!int.TryParse(QuantityBox.Text.Trim(), out quantity) || quantity < 0)
            {
                errors.Add("количество на складе должно быть целым числом, не меньше 0");
            }

            int discount;

            if (!int.TryParse(DiscountBox.Text.Trim(), out discount) || discount < 0 || discount > 100)
            {
                errors.Add("действующая скидка должна быть целым числом от 0 до 100");
            }

            if (errors.Count > 0)
            {
                Core.Error("Товар не сохранён. Исправьте данные:\n- " + string.Join("\n- ", errors));
                return;
            }

            int unitId = Core.GetUnitId(unit);

            if (unitId == 0)
            {
                return;
            }

            string oldPhoto = _product.Photo;
            string newPhoto = null;

            // Новое фото копируется в папку Images.
            if (_selectedPhotoFile != null)
            {
                try
                {
                    newPhoto = Core.SavePhoto(_selectedPhotoFile);
                }
                catch (Exception ex)
                {
                    Core.Error("Не удалось сохранить фото:\n" + ex.Message);
                    return;
                }
            }

            _product.ProductName = name;
            _product.CategoryId = ((Categories)CategoryBox.SelectedItem).CategoryId;
            _product.Description = DescriptionBox.Text.Trim();
            _product.ManufacturerId = ((Manufacturers)ManufacturerBox.SelectedItem).ManufacturerId;
            // Поставщик берётся из выпадающего списка.
            _product.SupplierId = supplier.SupplierId;
            _product.Price = price;
            _product.UnitId = unitId;
            _product.Quantity = quantity;
            _product.Discount = discount;

            if (newPhoto != null)
            {
                _product.Photo = newPhoto;
            }

            if (_isNew)
            {
                _product.ProductId = (Core.Db.Products.Any() ? Core.Db.Products.Max(p => p.ProductId) : 0) + 1;
                _product.Article = "P" + _product.ProductId;
                Core.Db.Products.Add(_product);
            }

            if (Core.Save())
            {
                // при замене фото старый файл удаляется из папки приложения
                if (newPhoto != null)
                {
                    Core.DeletePhoto(oldPhoto);
                }

                Core.Info("Товар сохранён.");
                NavigationService.GoBack();
            }
            else
            {
                Core.DeletePhoto(newPhoto);
            }
        }

        private void CancelButton_Click(object sender, RoutedEventArgs e)
        {
            NavigationService.GoBack();
        }
    }
}
