using System.Diagnostics;
using System.IO;
using System.Windows;
using System.Windows.Media;
using System.Windows.Media.Imaging;

namespace WpfAppImageView
{
    /// <summary>
    /// Interaction logic for MainWindow.xaml
    /// </summary>
    public partial class MainWindow : Window
    {
        public MainWindow()
        {
            InitializeComponent();
        }
        //1. Додаємо ключове слово async до обробника події кнопки
        private async void btnReadFile_Click(object sender, RoutedEventArgs e)
        {
            string dirPath = txtPath.Text;
            if(!Directory.Exists(dirPath))
            {
                MessageBox.Show("Папку не знайдено");
                return;
            }
            // Блокуємо кнопку на час завантаження, щоб користувач не натиснув її двічі
            btnReadFile.IsEnabled = false;

            try
            {
                Stopwatch sw = Stopwatch.StartNew();

                // 2. Запускаємо важку роботу у фоновому потоці через Task.Run і чекаємо результат через await.
                // Поки триває завантаження, UI-потік не блокується (вікно не "зависає").
                List<BitmapImage> images = await Task.Run(() => LoadImagesFromDirectory(dirPath));

                sw.Stop();
                string elapsedTime = string.Format("{0:00}:{1:00}:{2:00}.{3:00}",
                    sw.Elapsed.Hours, sw.Elapsed.Minutes, sw.Elapsed.Seconds,
                    sw.Elapsed.Milliseconds / 10);
                // 3. Після await ми АВТОМАТИЧНО повернулися в головний UI-потік!
                // Тому звертаємося до galleryList напряму без Dispatcher.Invoke.
                galleryList.ItemsSource = images;
                this.Title = $"Завантажено {images.Count} фото за {elapsedTime}";
            }
            catch (Exception ex)
            {
                MessageBox.Show($"Виникла помилка: {ex.Message}");
            }
            finally
            {
                // Розблоковуємо кнопку в будь-якому випадку (навіть якщо сталася помилка)
                btnReadFile.IsEnabled = true;
            }

        }
        // Чистий фоновий метод, який нічого не знає про інтерфейс (UI),
        // а лише читає файли та повертає готовий список зображень.
        
        private List<BitmapImage> LoadImagesFromDirectory(string dirPath)
        {
            var files = Directory.GetFiles(dirPath);
            var images = new List<BitmapImage>();

            foreach (var file in files)
            {
                try
                {
                    var bitmap = new BitmapImage();
                    bitmap.BeginInit();
                    bitmap.UriSource = new Uri(file);
                    bitmap.DecodePixelWidth = 300;
                    bitmap.CacheOption = BitmapCacheOption.OnLoad;
                    bitmap.EndInit();

                    // Freeze() все одно обов'язковий, бо BitmapImage створюється у фоновому потоці ThreadPool,
                    // а відображатися буде у головному UI-потоці!
                    bitmap.Freeze();

                    images.Add(bitmap);
                }
                catch
                {
                    // Ігноруємо файли, які не є зображеннями або пошкоджені
                }
            }

            return images;
        }

    }
}