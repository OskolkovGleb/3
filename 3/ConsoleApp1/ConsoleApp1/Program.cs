using System;
using System.Collections.Generic;
using System.IO;

namespace DelegatesAndEvents
{
    public static class CollectionExtensions
    {
        public static T? FindMaximum<T>(this IEnumerable<T> items, Func<T, float> selector) where T : class
        {
            if (items == null) throw new ArgumentNullException(nameof(items));
            if (selector == null) throw new ArgumentNullException(nameof(selector));

            T? maxItem = null;
            float maxValue = float.MinValue;

            foreach (var item in items)
            {
                if (item == null) continue;

                float value = selector(item);
                if (value > maxValue)
                {
                    maxValue = value;
                    maxItem = item;
                }
            }

            return maxItem;
        }

        // Дополнительный метод для nullable value типов
        public static T? FindMaximumValue<T>(this IEnumerable<T?> items, Func<T?, float> selector) where T : struct
        {
            if (items == null) throw new ArgumentNullException(nameof(items));
            if (selector == null) throw new ArgumentNullException(nameof(selector));

            T? maxItem = null;
            float maxValue = float.MinValue;

            foreach (var item in items)
            {
                float value = selector(item);
                if (value > maxValue)
                {
                    maxValue = value;
                    maxItem = item;
                }
            }

            return maxItem;
        }
    }

    public class FileEventArgs : EventArgs
    {
        public string FileName { get; }
        public bool StopSearch { get; set; }

        public FileEventArgs(string fileName)
        {
            FileName = fileName ?? throw new ArgumentNullException(nameof(fileName));
            StopSearch = false;
        }
    }

    public class DirectoryScanner
    {
        public event EventHandler<FileEventArgs>? FileDiscovered;

        public void ScanDirectory(string path)
        {
            if (!Directory.Exists(path))
                throw new DirectoryNotFoundException($"Каталог не найден: {path}");

            ScanDirectoryRecursive(path);
        }

        private void ScanDirectoryRecursive(string currentPath)
        {
            string[] files;
            try
            {
                files = Directory.GetFiles(currentPath);
            }
            catch (UnauthorizedAccessException)
            {
                return;
            }

            foreach (var file in files)
            {
                var fileName = Path.GetFileName(file);
                if (fileName == null) continue;

                var args = new FileEventArgs(fileName);
                OnFileDiscovered(args);

                if (args.StopSearch)
                    return;
            }

            string[] subdirectories;
            try
            {
                subdirectories = Directory.GetDirectories(currentPath);
            }
            catch (UnauthorizedAccessException)
            {
                return;
            }

            foreach (var directory in subdirectories)
            {
                ScanDirectoryRecursive(directory);
            }
        }

        protected virtual void OnFileDiscovered(FileEventArgs args)
        {
            FileDiscovered?.Invoke(this, args);
        }
    }

    class Program
    {
        static void Main(string[] args)
        {
            Console.WriteLine("=== Тест функции FindMaximum ===");

            var products = new List<Product>
            {
                new Product("Ноутбук", 45000m),
                new Product("Телефон", 32000m),
                new Product("Планшет", 28000m),
                new Product("Наушники", 7500m)
            };

            var mostExpensive = products.FindMaximum(p => (float)p.Price);
            if (mostExpensive != null)
            {
                Console.WriteLine($"Самый дорогой товар: {mostExpensive.Name} - {mostExpensive.Price:C}");
            }
            else
            {
                Console.WriteLine("Не найден самый дорогой товар.");
            }

            var numbers = new List<int?> { 10, 25, 5, 40, 15, null };
            var maxNumber = numbers.FindMaximumValue(n => n ?? 0);
            Console.WriteLine($"Максимальное число: {maxNumber}");

            var strings = new List<string> { "apple", "banana", "cherry", "date" };
            var longestString = strings.FindMaximum(s => s.Length);
            Console.WriteLine($"Самая длинная строка: {longestString}");

            Console.WriteLine("\n=== Тест сканирования каталога ===");

            var scanner = new DirectoryScanner();
            int fileCount = 0;
            bool searchCancelled = false;

            scanner.FileDiscovered += (sender, e) =>
            {
                fileCount++;
                Console.WriteLine($"Найден файл: {e.FileName}");

                if (fileCount >= 5)
                {
                    Console.WriteLine("   → Достигнут лимит в 5 файлов. Поиск прерван.");
                    e.StopSearch = true;
                    searchCancelled = true;
                }
            };

            try
            {
                string testDir = "TestDirectory";

                if (!Directory.Exists(testDir))
                {
                    Directory.CreateDirectory(testDir);
                    for (int i = 1; i <= 10; i++)
                    {
                        File.WriteAllText(Path.Combine(testDir, $"file{i}.txt"), $"Содержимое файла {i}");
                    }
                    Directory.CreateDirectory(Path.Combine(testDir, "Subfolder"));
                    File.WriteAllText(Path.Combine(testDir, "Subfolder", "subfile1.txt"), "Файл в подпапке");
                    Console.WriteLine($"Создана тестовая директория: {Path.GetFullPath(testDir)}");
                }

                Console.WriteLine("Начинаем сканирование...");
                scanner.ScanDirectory(testDir);

                if (searchCancelled)
                {
                    Console.WriteLine($"Сканирование прервано после {fileCount} файлов.");
                }
                else
                {
                    Console.WriteLine($"Сканирование завершено. Найдено файлов: {fileCount}");
                }
            }
            catch (Exception ex)
            {
                Console.WriteLine($"Ошибка: {ex.Message}");
            }

            Console.WriteLine("\n=== Тест с пользовательским обработчиком ===");

            var customScanner = new DirectoryScanner();
            customScanner.FileDiscovered += CustomFileHandler;

            try
            {
                customScanner.ScanDirectory(".");
                Console.WriteLine("Сканирование текущей директории завершено.");
            }
            catch (Exception ex)
            {
                Console.WriteLine($"Ошибка при сканировании: {ex.Message}");
            }

            Console.WriteLine("\nНажмите любую клавишу для выхода...");
            Console.ReadKey();
        }

        static void CustomFileHandler(object? sender, FileEventArgs e)
        {
            Console.WriteLine($"[Пользовательский обработчик] Файл: {e.FileName}");

            if (e.FileName.EndsWith(".cs"))
            {
                Console.WriteLine("   → Найден файл C#. Продолжаем поиск.");
            }
            else if (e.FileName.EndsWith(".txt"))
            {
                Console.WriteLine("   → Найден текстовый файл. Прерываем поиск.");
                e.StopSearch = true;
            }
        }
    }

    public class Product
    {
        public string Name { get; }
        public decimal Price { get; }

        public Product(string name, decimal price)
        {
            Name = name ?? throw new ArgumentNullException(nameof(name));
            Price = price;
        }
    }
}