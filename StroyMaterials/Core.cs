using System;
using System.Collections.Generic;
using System.Data.Entity;
using System.Diagnostics;
using System.Globalization;
using System.IO;
using System.Linq;
using System.Windows;
using System.Windows.Input;
using System.Windows.Media;
using System.Windows.Media.Imaging;

namespace StroyMaterials
{
    public static class Core
    {
        // Общий контекст базы данных приложения.
        public static StroyMaterialsEntities1 Db = new StroyMaterialsEntities1();

        // Текущий пользователь. У гостя CurrentUser равен null.
        public static Users CurrentUser;

        // Названия ролей из таблицы Roles
        public const string AdminRole = "Администратор";
        public const string ManagerRole = "Менеджер";

        public const int BigDiscountPercent = 12;

        public const double PhotoMaxWidth = 300;
        public const double PhotoMaxHeight = 200;

        public const string PhotoFolder = "Images";

        public static readonly CultureInfo RuCulture = new CultureInfo("ru-RU");

        private static BitmapImage _placeholder;

        public static bool IsAdmin
        {
            get
            {
                return CurrentUser != null && CurrentUser.RoleName == AdminRole;
            }
        }

        public static bool IsStaff
        {
            get
            {
                return CurrentUser != null && (CurrentUser.RoleName == AdminRole || CurrentUser.RoleName == ManagerRole);
            }
        }

        public static string CurrentUserName
        {
            get
            {
                return CurrentUser == null ? "Гость" : CurrentUser.FullName;
            }
        }

        // СООБЩЕНИЯ ПОЛЬЗОВАТЕЛЮ
        public static void Info(string text)
        {
            MessageBox.Show(text, "Информация", MessageBoxButton.OK, MessageBoxImage.Information);
        }

        public static void Error(string text)
        {
            MessageBox.Show(text, "Ошибка", MessageBoxButton.OK, MessageBoxImage.Error);
        }

        public static void Warning(string text)
        {
            MessageBox.Show(text, "Предупреждение", MessageBoxButton.OK, MessageBoxImage.Warning);
        }

        // Предупреждение о действии с вопросом "Да/Нет". true - пользователь нажал "Да"
        public static bool Confirm(string text)
        {
            return MessageBox.Show(text, "Предупреждение", MessageBoxButton.YesNo,
                                   MessageBoxImage.Warning) == MessageBoxResult.Yes;
        }

        // АВТОРИЗАЦИЯ
        public static Users Login(string login, string password)
        {
            Users user = Db.Users.FirstOrDefault(u => u.Login == login);

           
            if (user != null && user.Password == password)
            {
                return user;
            }

            return null;
        }

        // СОХРАНЕНИЕ В БД
        public static bool Save()
        {
            try
            {
                Db.SaveChanges();
                return true;
            }
            catch (Exception ex)
            {
                // После ошибки снимаем с записей отметки о несохранённых изменениях.
                foreach (var entry in Db.ChangeTracker.Entries().ToList())
                {
                    if (entry.State == EntityState.Added)
                        entry.State = EntityState.Detached;
                    else if (entry.State == EntityState.Modified || entry.State == EntityState.Deleted)
                        entry.State = EntityState.Unchanged;
                }

                DatabaseError(ex);
                return false;
            }
        }

        public static void DatabaseError(Exception exception)
        {
            string detail = exception.GetBaseException().Message;
            Debug.WriteLine(detail);
            Error("Не удалось выполнить операцию с базой данных. Проверьте подключение и введённые данные.\n" + detail);
        }


        // Загружает фото товара. Если фото нет или файл не найден - возвращает картинку-заглушку picture.png.
        public static BitmapImage LoadPhoto(string relativePath)
        {
            if (!string.IsNullOrWhiteSpace(relativePath))
            {
                string fullPath = Path.Combine(AppDomain.CurrentDomain.BaseDirectory, relativePath);

                if (File.Exists(fullPath))
                {
                    try
                    {
                        return LoadImageFile(fullPath);
                    }
                    catch (Exception ex)
                    {
                        Debug.WriteLine("Не удалось прочитать фото " + fullPath + ": " + ex.Message);
                    }
                }
            }

            if (_placeholder == null)
            {
                _placeholder = new BitmapImage(new Uri("pack://application:,,,/Resources/picture.png"));
                _placeholder.Freeze();
            }

            return _placeholder;
        }


        // Читает картинку из файла целиком (OnLoad), чтобы файл не оставался заблокированным

        public static BitmapImage LoadImageFile(string fullPath)
        {
            BitmapImage image = new BitmapImage();
            image.BeginInit();
            image.CacheOption = BitmapCacheOption.OnLoad;
            image.UriSource = new Uri(fullPath);
            image.EndInit();
            image.Freeze();
            return image;
        }


        // Копирует фото в Images и при необходимости уменьшает его
        public static string SavePhoto(string sourceFile)
        {
            BitmapImage source = LoadImageFile(sourceFile);
            double scale = Math.Min(PhotoMaxWidth / source.PixelWidth, PhotoMaxHeight / source.PixelHeight);
            BitmapSource result = source;

            if (scale < 1.0)
            {
                result = new TransformedBitmap(source, new ScaleTransform(scale, scale));
            }

            string folder = Path.Combine(AppDomain.CurrentDomain.BaseDirectory, PhotoFolder);
            Directory.CreateDirectory(folder);
            string fileName = Guid.NewGuid().ToString("N") + ".jpg";

            JpegBitmapEncoder encoder = new JpegBitmapEncoder();
            encoder.Frames.Add(BitmapFrame.Create(result));

            using (FileStream stream = File.Create(Path.Combine(folder, fileName)))
            {
                encoder.Save(stream);
            }

            return Path.Combine(PhotoFolder, fileName);
        }

        // Удаляет файл фотографии из папки приложения (если он есть)
        public static void DeletePhoto(string relativePath)
        {
            if (string.IsNullOrWhiteSpace(relativePath))
            {
                return;
            }

            try
            {
                string fullPath = Path.Combine(AppDomain.CurrentDomain.BaseDirectory, relativePath);

                string photoDirectory = Path.Combine(AppDomain.CurrentDomain.BaseDirectory, PhotoFolder);
                if (Path.GetDirectoryName(Path.GetFullPath(fullPath)) == photoDirectory
                    && !Db.Products.Any(p => p.Photo == relativePath))
                {
                    File.Delete(fullPath);
                }
            }
            catch (Exception ex)
            {
                Debug.WriteLine("Не удалось удалить фото " + relativePath + ": " + ex.Message);
            }
        }

        // ОГРАНИЧЕНИЯ ВВОДА 
        public static void OnlyDigits(object sender, TextCompositionEventArgs e)
        {
            e.Handled = !e.Text.All(char.IsDigit);
        }

        public static void OnlyDecimal(object sender, TextCompositionEventArgs e)
        {
            e.Handled = !e.Text.All(c => char.IsDigit(c) || c == ',' || c == '.');
        }
    }


    public partial class Users
    {
        public string RoleName
        {
            get
            {
                Roles role = Core.Db.Roles.Find(RoleId);
                return role == null ? string.Empty : role.RoleName;
            }
        }
    }

    public partial class Products
    {
        public string CategoryName
        {
            get
            {
                Categories category = Core.Db.Categories.Find(CategoryId);
                return category == null ? string.Empty : category.CategoryName;
            }
        }

        public string ManufacturerName
        {
            get
            {
                Manufacturers manufacturer = Core.Db.Manufacturers.Find(ManufacturerId);
                return manufacturer == null ? string.Empty : manufacturer.ManufacturerName;
            }
        }

        public string SupplierName
        {
            get
            {
                Suppliers supplier = Core.Db.Suppliers.Find(SupplierId);
                return supplier == null ? string.Empty : supplier.SupplierName;
            }
        }

        public string UnitName
        {
            get
            {
                Units unit = Core.Db.Units.Find(UnitId);
                return unit == null ? string.Empty : unit.UnitName;
            }
        }

        // Заголовок карточки: "Категория | Наименование"
        public string TitleLine
        {
            get
            {
                return CategoryName + " | " + ProductName;
            }
        }

        // Скидка больше 12% - строка подсвечивается цветом #F4A460
        public bool IsBigDiscount
        {
            get
            {
                return Discount > Core.BigDiscountPercent;
            }
        }

        // Товара нет на складе - строка выделяется голубым цветом
        public bool IsOutOfStock
        {
            get
            {
                return Quantity <= 0;
            }
        }

        // Цена снижена: основная цена зачёркивается, рядом показывается итоговая
        public bool HasDiscount
        {
            get
            {
                return Discount > 0;
            }
        }

        public decimal FinalPrice
        {
            get
            {
                return Math.Round(Price * (100 - Discount) / 100m, 2);
            }
        }

        public string PriceText
        {
            get
            {
                return Price.ToString("N2", Core.RuCulture);
            }
        }

        public string FinalPriceText
        {
            get
            {
                return FinalPrice.ToString("N2", Core.RuCulture);
            }
        }

        public BitmapImage PhotoImage
        {
            get
            {
                return Core.LoadPhoto(Photo);
            }
        }

        // Все текстовые данные товара в одной строке (в нижнем регистре) - для поиска
        public string SearchText
        {
            get
            {
                return string.Join(" ", Article, ProductName, Description, CategoryName,
                                   ManufacturerName, SupplierName, UnitName).ToLower();
            }
        }
    }

    public partial class Orders
    {
        // Состав заказа в виде "артикул, количество, артикул, количество"
        public string ArticleText
        {
            get
            {
                List<string> parts = new List<string>();
                List<OrderItems> items = Core.Db.OrderItems.Where(i => i.OrderId == OrderId)
                                                           .OrderBy(i => i.ProductId).ToList();

                foreach (OrderItems item in items)
                {
                    Products product = Core.Db.Products.Find(item.ProductId);
                    parts.Add((product == null ? "?" : product.Article) + ", " + item.Quantity);
                }

                return string.Join(", ", parts);
            }
        }

        public string StatusName
        {
            get
            {
                Statuses status = Core.Db.Statuses.Find(StatusId);
                return status == null ? string.Empty : status.StatusName;
            }
        }

        public string PickupAddress
        {
            get
            {
                PickupPoints point = Core.Db.PickupPoints.Find(PickupPointId);
                return point == null ? string.Empty : point.Address;
            }
        }

        public string OrderDateText
        {
            get
            {
                return OrderDate.ToString("dd.MM.yyyy");
            }
        }

        public string DeliveryDateText
        {
            get
            {
                return DeliveryDate.ToString("dd.MM.yyyy");
            }
        }
    }
}
