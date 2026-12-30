using System;
using System.Collections.Concurrent;
using System.IO;
using System.Net;
using System.Net.Http;
using System.Reflection;
using System.Threading.Tasks;
using System.Windows.Media;
using System.Windows.Media.Imaging;

namespace StalcraftAuctionHelper
{
    public static class RarityPalette
    {
        public static Color GetColor(int? quality, string rankColor)
        {
            if (quality.HasValue)
            {
                switch (quality.Value)
                {
                    case 0: return ParseHex("#C8D0DC"); // Обычный
                    case 1: return ParseHex("#4ADE80"); // Необычный (Зелёный)
                    case 2: return ParseHex("#60A5FA"); // Особый (Синий)
                    case 3: return ParseHex("#C084FC"); // Редкий (Фиолетовый)
                    case 4: return ParseHex("#F87171"); // Исключительный (Красный)
                    case 5: return ParseHex("#FBBF24"); // Легендарный (Золотой)
                }
            }

            switch (rankColor ?? "")
            {
                case "RANK_NEWBIE": return ParseHex("#4ADE80");
                case "RANK_STALKER": return ParseHex("#60A5FA");
                case "RANK_VETERAN": return ParseHex("#C084FC");
                case "RANK_MASTER": return ParseHex("#F87171");
                case "RANK_LEGEND": return ParseHex("#FBBF24");
                default: return ParseHex("#94A3B8");
            }
        }

        public static SolidColorBrush GetBrush(int? quality, string rankColor)
        {
            var b = new SolidColorBrush(GetColor(quality, rankColor));
            b.Freeze();
            return b;
        }

        public static SolidColorBrush GetTintBrush(int? quality, string rankColor)
        {
            Color c = GetColor(quality, rankColor);
            var b = new SolidColorBrush(Color.FromArgb(36, c.R, c.G, c.B));
            b.Freeze();
            return b;
        }

        public static string GetDisplayLabel(int? quality, string rankLabelRu)
        {
            if (quality.HasValue) return ProfitCalculator.FormatQuality(quality);
            if (!string.IsNullOrEmpty(rankLabelRu)) return rankLabelRu;
            return "Обычный";
        }

        private static Color ParseHex(string hex)
        {
            return (Color)ColorConverter.ConvertFromString(hex);
        }
    }

    public sealed class IconCacheService
    {
        private static readonly string[] BaseIconRoots = new[]
        {
            "https://raw.githubusercontent.com/EXBO-Studio/stalcraft-database/main/ru",
            "https://raw.githubusercontent.com/EXBO-Studio/stalzone-database/main/ru"
        };

        private static readonly HttpClient Http = CreateHttpClient();
        private readonly ConcurrentDictionary<string, BitmapImage> _memCache = new ConcurrentDictionary<string, BitmapImage>(StringComparer.OrdinalIgnoreCase);
        private readonly ConcurrentDictionary<string, Task<BitmapImage>> _inFlight = new ConcurrentDictionary<string, Task<BitmapImage>>(StringComparer.OrdinalIgnoreCase);

        public string CacheDir
        {
            get { return Path.Combine(AppDomain.CurrentDomain.BaseDirectory, "icons_cache"); }
        }

        private static HttpClient CreateHttpClient()
        {
            ServicePointManager.SecurityProtocol |= SecurityProtocolType.Tls12;
            var client = new HttpClient { Timeout = TimeSpan.FromSeconds(12) };
            client.DefaultRequestHeaders.UserAgent.ParseAdd("StalcraftAuctionHelper/4.2");
            return client;
        }

        public BitmapImage TryGetMemoryOrDisk(string itemId)
        {
            if (string.IsNullOrWhiteSpace(itemId)) return null;
            BitmapImage mem;
            if (_memCache.TryGetValue(itemId, out mem)) return mem;

            if (string.Equals(itemId, "dm6l2", StringComparison.OrdinalIgnoreCase))
            {
                BitmapImage embedded = LoadEmbeddedPng("dm6l2_icon.png");
                if (embedded != null)
                {
                    _memCache[itemId] = embedded;
                    return embedded;
                }
            }

            string file = Path.Combine(CacheDir, SafeFileName(itemId) + ".png");
            if (File.Exists(file))
            {
                BitmapImage img = LoadBitmapFromFile(file);
                if (img != null)
                {
                    _memCache[itemId] = img;
                    return img;
                }
            }
            return null;
        }

        private static BitmapImage LoadEmbeddedPng(string resourceSuffix)
        {
            try
            {
                Assembly asm = Assembly.GetExecutingAssembly();
                foreach (string name in asm.GetManifestResourceNames())
                {
                    if (name.EndsWith(resourceSuffix, StringComparison.OrdinalIgnoreCase))
                    {
                        using (Stream s = asm.GetManifestResourceStream(name))
                        {
                            if (s == null) continue;
                            using (var ms = new MemoryStream())
                            {
                                s.CopyTo(ms);
                                return LoadBitmapFromBytes(ms.ToArray());
                            }
                        }
                    }
                }
            }
            catch
            {
            }
            return null;
        }

        public Task<BitmapImage> GetIconAsync(string itemId, string iconPath, string fallbackIconPath)
        {
            if (string.IsNullOrWhiteSpace(itemId)) return Task.FromResult<BitmapImage>(null);

            BitmapImage cached = TryGetMemoryOrDisk(itemId);
            if (cached != null) return Task.FromResult(cached);

            return _inFlight.GetOrAdd(itemId, id => FetchAndCacheInternalAsync(id, iconPath, fallbackIconPath));
        }

        private async Task<BitmapImage> FetchAndCacheInternalAsync(string itemId, string iconPath, string fallbackIconPath)
        {
            try
            {
                string file = Path.Combine(CacheDir, SafeFileName(itemId) + ".png");

                byte[] bytes = null;
                if (!string.IsNullOrWhiteSpace(iconPath))
                    bytes = await TryDownloadBytesAsync(iconPath).ConfigureAwait(false);

                if (bytes == null && !string.IsNullOrWhiteSpace(fallbackIconPath))
                    bytes = await TryDownloadBytesAsync(fallbackIconPath).ConfigureAwait(false);

                if (bytes != null && bytes.Length > 64)
                {
                    try
                    {
                        if (!Directory.Exists(CacheDir)) Directory.CreateDirectory(CacheDir);
                        File.WriteAllBytes(file, bytes);
                    }
                    catch
                    {
                    }

                    BitmapImage bmp = LoadBitmapFromBytes(bytes);
                    if (bmp != null)
                    {
                        _memCache[itemId] = bmp;
                        return bmp;
                    }
                }
            }
            catch
            {
            }
            finally
            {
                Task<BitmapImage> removed;
                _inFlight.TryRemove(itemId, out removed);
            }
            return null;
        }

        private static async Task<byte[]> TryDownloadBytesAsync(string relPath)
        {
            string clean = relPath.StartsWith("/") ? relPath : ("/" + relPath);
            foreach (string root in BaseIconRoots)
            {
                try
                {
                    using (var resp = await Http.GetAsync(root + clean).ConfigureAwait(false))
                    {
                        if (!resp.IsSuccessStatusCode) continue;
                        return await resp.Content.ReadAsByteArrayAsync().ConfigureAwait(false);
                    }
                }
                catch
                {
                }
            }
            return null;
        }

        private static BitmapImage LoadBitmapFromFile(string path)
        {
            try
            {
                byte[] bytes = File.ReadAllBytes(path);
                return LoadBitmapFromBytes(bytes);
            }
            catch
            {
                return null;
            }
        }

        private static BitmapImage LoadBitmapFromBytes(byte[] bytes)
        {
            try
            {
                using (var ms = new MemoryStream(bytes))
                {
                    var bmp = new BitmapImage();
                    bmp.BeginInit();
                    bmp.CreateOptions = BitmapCreateOptions.IgnoreColorProfile;
                    bmp.CacheOption = BitmapCacheOption.OnLoad;
                    bmp.StreamSource = ms;
                    bmp.EndInit();
                    bmp.Freeze();
                    return bmp;
                }
            }
            catch
            {
                return null;
            }
        }

        private static string SafeFileName(string id)
        {
            foreach (char c in Path.GetInvalidFileNameChars())
                id = id.Replace(c, '_');
            return id;
        }
    }
}
