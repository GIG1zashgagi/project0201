using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Media.Imaging;

namespace CycleShop
{
    public static class ImageHelper
    {
        public const int MaxWidth = 300;
        public const int MaxHeight = 200;

        public static string AppFolder
        {
            get { return AppDomain.CurrentDomain.BaseDirectory; }
        }

        private static string imagesFolder;


        public static string ImagesFolder
        {
            get
            {
                if (imagesFolder == null)
                {
                    imagesFolder = FindImagesFolder();
                }

                return imagesFolder;
            }
        }

        private static string FindImagesFolder()
        {
            string folder = AppFolder;

            for (int level = 0; level < 6 && folder != null; level++)
            {
                string candidate = Path.Combine(folder, "Images");

                if (Directory.Exists(candidate) && File.Exists(Path.Combine(candidate, "picture.png")))
                {
                    return candidate;
                }

                DirectoryInfo parent = Directory.GetParent(folder);
                folder = parent == null ? null : parent.FullName;
            }

            return Path.Combine(AppFolder, "Images");
        }

        public static BitmapImage LoadImage(string relativePath)
        {
            string fullPath = null;

            if (!string.IsNullOrWhiteSpace(relativePath))
            {
                fullPath = Path.Combine(ImagesFolder, Path.GetFileName(relativePath));
            }

            if (fullPath == null || !File.Exists(fullPath))
            {
                fullPath = Path.Combine(ImagesFolder, "picture.png");
            }

            if (!File.Exists(fullPath))
            {
                return null;
            }

            return LoadFromFile(fullPath);
        }

        public static BitmapImage LoadFromFile(string fullPath)
        {
            BitmapImage image = new BitmapImage();
            image.BeginInit();
            image.CacheOption = BitmapCacheOption.OnLoad;
            image.UriSource = new Uri(fullPath);
            image.EndInit();
            return image;
        }

        public static string SaveResizedPhoto(string sourcePath)
        {
            BitmapImage source = LoadFromFile(sourcePath);

            double scaleX = (double)MaxWidth / source.PixelWidth;
            double scaleY = (double)MaxHeight / source.PixelHeight;
            double scale = Math.Min(Math.Min(scaleX, scaleY), 1.0);

            BitmapSource result = source;

            if (scale < 1.0)
            {
                result = new TransformedBitmap(source, new System.Windows.Media.ScaleTransform(scale, scale));
            }

            Directory.CreateDirectory(ImagesFolder);

            string fileName = "photo_" + Guid.NewGuid().ToString("N") + ".jpg";
            string fullPath = Path.Combine(ImagesFolder, fileName);

            JpegBitmapEncoder encoder = new JpegBitmapEncoder();
            encoder.Frames.Add(BitmapFrame.Create(result));

            using (FileStream stream = new FileStream(fullPath, FileMode.Create))
            {
                encoder.Save(stream);
            }

            return "Images/" + fileName;
        }

        public static void DeletePhoto(string relativePath)
        {
            if (string.IsNullOrWhiteSpace(relativePath))
            {
                return;
            }

            string fullPath = Path.Combine(ImagesFolder, Path.GetFileName(relativePath));

            if (!File.Exists(fullPath))
            {
                return;
            }

            string fileName = Path.GetFileName(fullPath).ToLower();

            if (fileName == "picture.png" || fileName.StartsWith("logo") || fileName.StartsWith("icon"))
            {
                return;
            }

            try
            {
                File.Delete(fullPath);
            }
            catch (IOException)
            {
            }
        }

        public static void ApplyWindowStyle(Window window, Image logoControl)
        {
            string iconPath = Path.Combine(ImagesFolder, "icon.ico");

            if (File.Exists(iconPath))
            {
                window.Icon = BitmapFrame.Create(new Uri(iconPath));
            }

            if (logoControl != null)
            {
                string logoPath = FindLogo();

                if (logoPath != null)
                {
                    logoControl.Source = LoadFromFile(logoPath);
                }
            }
        }

        private static string FindLogo()
        {
            if (!Directory.Exists(ImagesFolder))
            {
                return null;
            }

            string[] files = Directory.GetFiles(ImagesFolder, "logo*.*");

            if (files.Length > 0)
            {
                return files[0];
            }

            return null;
        }
    }
}
