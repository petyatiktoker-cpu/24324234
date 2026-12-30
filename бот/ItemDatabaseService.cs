using System;
using System.Collections;
using System.Collections.Generic;
using System.IO;
using System.Net;
using System.Net.Http;
using System.Reflection;
using System.Text;
using System.Threading.Tasks;
using System.Web.Script.Serialization;
using System.Windows.Media;

namespace StalcraftAuctionHelper
{
    public sealed class CatalogItem
    {
        public string Id { get; set; }
        public string NameRu { get; set; }
        public string NameEn { get; set; }
        public string RankColor { get; set; }
        public string RankLabelRu { get; set; }
        public string CategoryPath { get; set; }
        public string CategoryRu { get; set; }
        public string IconPath { get; set; }
        public string FallbackIconPath { get; set; }
        public ImageSource IconImage { get; set; }

        public SolidColorBrush RarityBrush
        {
            get { return RarityPalette.GetBrush(null, RankColor); }
        }

        public SolidColorBrush RarityTintBrush
        {
            get { return RarityPalette.GetTintBrush(null, RankColor); }
        }

        public string PrimaryName
        {
            get { return !string.IsNullOrEmpty(NameRu) ? NameRu : NameEn; }
        }

        public string DisplayName
        {
            get
            {
                if (!string.IsNullOrEmpty(RankLabelRu))
                    return string.Format("{0} ({1})  [{2}]", PrimaryName, RankLabelRu, Id);
                return string.Format("{0}  [{1}]", PrimaryName, Id);
            }
        }
    }

    public sealed class ItemDatabaseService
    {
        private static readonly string[] DatabaseUrls = new[]
        {
            "https://raw.githubusercontent.com/EXBO-Studio/stalcraft-database/main/ru/listing.json",
            "https://raw.githubusercontent.com/EXBO-Studio/stalzone-database/main/ru/listing.json",
            "https://raw.githubusercontent.com/EXBO-Studio/stalcraft-database/main/global/listing.json"
        };

        // Items missing from EXBO's public listing.json but actively traded on the auction
        private static readonly CatalogItem[] ExtraKnownItems = new[]
        {
            new CatalogItem { Id = "dm6l2", NameRu = "Протоартефакт", NameEn = "Protoartefact", RankColor = "RANK_STALKER", RankLabelRu = "Разные редкости", CategoryPath = "/items/artefact/dm6l2.json", CategoryRu = "Артефакты", IconPath = "/icons/misc/dm6l2.png" },
            new CatalogItem { Id = "y4gr3", NameRu = "Крупный артефактный фрагмент", NameEn = "Large artifact fragment", RankColor = "RANK_VETERAN", RankLabelRu = "Фиолет.", CategoryPath = "/items/misc/y4gr3.json", IconPath = "/icons/misc/y4gr3.png", FallbackIconPath = "/icons/misc/w39k3.png" },
            new CatalogItem { Id = "9yly", NameRu = "Композитная пластина V", NameEn = "Composite plate V", RankColor = "RANK_MASTER", RankLabelRu = "Красный", CategoryPath = "/items/other/9yly.json", IconPath = "/icons/other/9yly.png" },
            new CatalogItem { Id = "6gk0", NameRu = "Композитная пластина IV", NameEn = "Composite plate IV", RankColor = "RANK_VETERAN", RankLabelRu = "Фиолет.", CategoryPath = "/items/other/6gk0.json", IconPath = "/icons/other/6gk0.png" },
            new CatalogItem { Id = "526g", NameRu = "Патрон 7.62 мм жгучий", NameEn = "7.62 mm Incendiary", RankColor = "RANK_VETERAN", RankLabelRu = "Фиолет.", CategoryPath = "/items/ammo/526g.json", IconPath = "/icons/ammo/526g.png" },
            new CatalogItem { Id = "mjyj", NameRu = "Патрон 12 калибра «Кислотный дракон»", NameEn = "12g Acid Dragon", RankColor = "RANK_VETERAN", RankLabelRu = "Фиолет.", CategoryPath = "/items/ammo/mjyj.json", IconPath = "/icons/ammo/mjyj.png" },
            new CatalogItem { Id = "wwjo", NameRu = "Вещмешок", NameEn = "Duffel bag", RankColor = "DEFAULT", RankLabelRu = "Обычный", CategoryPath = "/items/other/wwjo.json", IconPath = "/icons/other/29o6.png" },
            new CatalogItem { Id = "p1nw", NameRu = "Набор скальпелей", NameEn = "Scalpel kit", RankColor = "DEFAULT", RankLabelRu = "Обычный", CategoryPath = "/items/other/p1nw.json", IconPath = "/icons/other/p1nw.png" },
            new CatalogItem { Id = "z7lk", NameRu = "Канистра с дизелем", NameEn = "Diesel canister", RankColor = "DEFAULT", RankLabelRu = "Обычный", CategoryPath = "/items/other/z7lk.json", IconPath = "/icons/other/z7lk.png" },
            new CatalogItem { Id = "2426", NameRu = "Ключ-карта Врат", NameEn = "Gate keycard", RankColor = "RANK_MASTER", RankLabelRu = "Красный", CategoryPath = "/items/other/2426.json", IconPath = "/icons/other/2426.png" }
        };

        private static readonly HttpClient Http = CreateHttpClient();
        private readonly List<CatalogItem> _items = new List<CatalogItem>();

        public int Count { get { return _items.Count; } }
        public string CachePath
        {
            get { return Path.Combine(AppDomain.CurrentDomain.BaseDirectory, "items_cache.json"); }
        }
        public string CustomItemsPath
        {
            get { return Path.Combine(AppDomain.CurrentDomain.BaseDirectory, "custom_items.ini"); }
        }

        private static HttpClient CreateHttpClient()
        {
            ServicePointManager.SecurityProtocol |= SecurityProtocolType.Tls12;
            var client = new HttpClient { Timeout = TimeSpan.FromSeconds(30) };
            client.DefaultRequestHeaders.UserAgent.ParseAdd("StalcraftAuctionHelper/4.2");
            return client;
        }

        public bool LoadInitial()
        {
            if (LoadFromCache()) return true;
            if (LoadFromEmbeddedResource()) return true;
            lock (_items)
            {
                _items.Clear();
                MergeExtraAndCustomItems(_items);
            }
            return _items.Count > 0;
        }

        public bool LoadFromCache()
        {
            if (!File.Exists(CachePath)) return false;
            try
            {
                string json = File.ReadAllText(CachePath, Encoding.UTF8);
                return ParseListingJson(json) > 0;
            }
            catch
            {
                return false;
            }
        }

        public bool LoadFromEmbeddedResource()
        {
            try
            {
                Assembly asm = Assembly.GetExecutingAssembly();
                foreach (string resName in asm.GetManifestResourceNames())
                {
                    if (resName.EndsWith("items_cache.json", StringComparison.OrdinalIgnoreCase))
                    {
                        using (Stream stream = asm.GetManifestResourceStream(resName))
                        {
                            if (stream == null) continue;
                            using (var reader = new StreamReader(stream, Encoding.UTF8))
                            {
                                string json = reader.ReadToEnd();
                                return ParseListingJson(json) > 0;
                            }
                        }
                    }
                }
            }
            catch
            {
            }
            return false;
        }

        public void AddCustomItem(string id, string nameRu, string rankColor)
        {
            if (string.IsNullOrWhiteSpace(id)) return;
            string cleanId = id.Trim();
            string cleanName = string.IsNullOrWhiteSpace(nameRu) ? cleanId : nameRu.Trim().Replace("|", "/");
            string cleanColor = string.IsNullOrWhiteSpace(rankColor) ? "DEFAULT" : rankColor;

            try
            {
                var lines = new List<string>();
                if (File.Exists(CustomItemsPath))
                    lines.AddRange(File.ReadAllLines(CustomItemsPath, Encoding.UTF8));

                lines.RemoveAll(l => l.StartsWith(cleanId + "|", StringComparison.OrdinalIgnoreCase));
                lines.Add(string.Format("{0}|{1}|{2}", cleanId, cleanName, cleanColor));
                File.WriteAllLines(CustomItemsPath, lines.ToArray(), Encoding.UTF8);
            }
            catch
            {
            }

            lock (_items)
            {
                _items.RemoveAll(x => string.Equals(x.Id, cleanId, StringComparison.OrdinalIgnoreCase));
                _items.Insert(0, new CatalogItem
                {
                    Id = cleanId,
                    NameRu = cleanName,
                    NameEn = cleanName,
                    RankColor = cleanColor,
                    RankLabelRu = MapRankLabel(cleanColor),
                    IconPath = "/icons/misc/55ymq.png"
                });
            }
        }

        public async Task<int> DownloadAndCacheAsync()
        {
            Exception lastError = null;
            foreach (string url in DatabaseUrls)
            {
                try
                {
                    using (var resp = await Http.GetAsync(url).ConfigureAwait(false))
                    {
                        if (!resp.IsSuccessStatusCode) continue;
                        string json = await resp.Content.ReadAsStringAsync().ConfigureAwait(false);
                        int parsed = ParseListingJson(json);
                        if (parsed > 0)
                        {
                            File.WriteAllText(CachePath, json, Encoding.UTF8);
                            return parsed;
                        }
                    }
                }
                catch (Exception ex)
                {
                    lastError = ex;
                }
            }

            if (lastError != null) throw lastError;
            throw new InvalidOperationException("Не удалось загрузить базу предметов ни с одного зеркала GitHub.");
        }

        private int ParseListingJson(string json)
        {
            if (string.IsNullOrWhiteSpace(json)) return 0;

            var ser = new JavaScriptSerializer { MaxJsonLength = int.MaxValue };
            object root = ser.DeserializeObject(json);
            var arr = root as object[];
            if (arr == null)
            {
                var list = root as ArrayList;
                if (list != null) arr = list.ToArray();
            }
            if (arr == null) return 0;

            var loaded = new List<CatalogItem>(arr.Length + ExtraKnownItems.Length);
            var dedupeKeys = new HashSet<string>(StringComparer.OrdinalIgnoreCase);
            foreach (object obj in arr)
            {
                var dict = obj as Dictionary<string, object>;
                if (dict == null) continue;

                string dataPath = GetStr(dict, "data");
                if (string.IsNullOrEmpty(dataPath)) continue;

                string id = Path.GetFileNameWithoutExtension(dataPath);
                if (string.IsNullOrEmpty(id)) continue;

                string nameRu = "";
                string nameEn = "";
                if (dict.ContainsKey("name"))
                {
                    var nameObj = dict["name"] as Dictionary<string, object>;
                    if (nameObj != null && nameObj.ContainsKey("lines"))
                    {
                        var linesObj = nameObj["lines"] as Dictionary<string, object>;
                        if (linesObj != null)
                        {
                            nameRu = GetStr(linesObj, "ru");
                            nameEn = GetStr(linesObj, "en");
                        }
                    }
                }

                if (string.IsNullOrEmpty(nameRu) && string.IsNullOrEmpty(nameEn)) continue;

                string color = GetStr(dict, "color");
                string iconPath = GetStr(dict, "icon");
                string catRu = MapCategoryRu(dataPath);
                string rankRu = MapRankLabel(color);
                string primary = !string.IsNullOrEmpty(nameRu) ? nameRu : nameEn;

                // Deduplicate identical (Name + Category + Rarity) entries from EXBO listing.json
                string dedupeKey = primary + "|" + catRu + "|" + rankRu;
                if (!dedupeKeys.Add(dedupeKey)) continue;

                loaded.Add(new CatalogItem
                {
                    Id = id,
                    NameRu = nameRu,
                    NameEn = nameEn,
                    RankColor = color,
                    RankLabelRu = rankRu,
                    CategoryPath = dataPath,
                    CategoryRu = catRu,
                    IconPath = iconPath
                });
            }

            MergeExtraAndCustomItems(loaded);

            lock (_items)
            {
                _items.Clear();
                _items.AddRange(loaded);
            }
            return loaded.Count;
        }

        private void MergeExtraAndCustomItems(List<CatalogItem> list)
        {
            var existingIds = new HashSet<string>(StringComparer.OrdinalIgnoreCase);
            var existingKeys = new HashSet<string>(StringComparer.OrdinalIgnoreCase);
            foreach (CatalogItem item in list)
            {
                if (!string.IsNullOrEmpty(item.Id)) existingIds.Add(item.Id);
                existingKeys.Add(item.PrimaryName + "|" + item.CategoryRu + "|" + item.RankLabelRu);
            }

            int insertIdx = 0;
            if (File.Exists(CustomItemsPath))
            {
                try
                {
                    foreach (string line in File.ReadAllLines(CustomItemsPath, Encoding.UTF8))
                    {
                        string[] p = line.Split('|');
                        if (p.Length < 2) continue;
                        string cid = p[0].Trim();
                        string cname = p[1].Trim();
                        string ccolor = p.Length >= 3 ? p[2].Trim() : "DEFAULT";
                        if (!string.IsNullOrEmpty(cid) && !existingIds.Contains(cid))
                        {
                            list.Insert(insertIdx++, new CatalogItem
                            {
                                Id = cid,
                                NameRu = cname,
                                NameEn = cname,
                                RankColor = ccolor,
                                RankLabelRu = MapRankLabel(ccolor),
                                IconPath = "/icons/misc/55ymq.png"
                            });
                            existingIds.Add(cid);
                        }
                    }
                }
                catch
                {
                }
            }

            foreach (CatalogItem extra in ExtraKnownItems)
            {
                if (string.IsNullOrEmpty(extra.CategoryRu))
                    extra.CategoryRu = MapCategoryRu(extra.CategoryPath);
                string key = extra.PrimaryName + "|" + extra.CategoryRu + "|" + extra.RankLabelRu;
                if (!existingIds.Contains(extra.Id) && existingKeys.Add(key))
                {
                    list.Insert(insertIdx++, extra);
                    existingIds.Add(extra.Id);
                }
            }
        }

        public static string MapCategoryRu(string dataPath)
        {
            if (string.IsNullOrEmpty(dataPath)) return "Разное";
            string p = dataPath.ToLowerInvariant();
            if (p.Contains("/artefact/")) return "Артефакты";
            if (p.Contains("/weapon")) return "Оружие";
            if (p.Contains("/armor/")) return "Броня";
            if (p.Contains("/containers/") || p.Contains("/backpacks/")) return "Контейнеры";
            if (p.Contains("/attachment/") || p.Contains("/device/")) return "Обвесы";
            if (p.Contains("/supply/") || p.Contains("/medicine/") || p.Contains("/bullet/") || p.Contains("/grenade/")) return "Расходники";
            if (p.Contains("hideout")) return "Убежище";
            return "Разное";
        }

        public static string MapRankLabel(string color)
        {
            switch (color)
            {
                case "RANK_NEWBIE": return "Зелёный";
                case "RANK_STALKER": return "Синий";
                case "RANK_VETERAN": return "Фиолет.";
                case "RANK_MASTER": return "Красный";
                case "RANK_LEGEND": return "Золотой";
                case "DEFAULT": return "Обычный";
                default: return "";
            }
        }

        public List<CatalogItem> Search(string query, int maxResults = 150, string categoryFilter = "Все", string rankFilter = "Все цвета")
        {
            var results = new List<CatalogItem>();
            string q = (query ?? "").Trim();
            string[] tokens = string.IsNullOrEmpty(q)
                ? new string[0]
                : q.Split(new[] { ' ' }, StringSplitOptions.RemoveEmptyEntries);

            bool filterCat = !string.IsNullOrEmpty(categoryFilter) && categoryFilter != "Все";
            bool filterRank = !string.IsNullOrEmpty(rankFilter) && rankFilter != "Все цвета";

            lock (_items)
            {
                foreach (CatalogItem item in _items)
                {
                    if (filterCat && !string.Equals(item.CategoryRu, categoryFilter, StringComparison.OrdinalIgnoreCase))
                        continue;
                    if (filterRank && !string.Equals(item.RankLabelRu, rankFilter, StringComparison.OrdinalIgnoreCase))
                        continue;
                    if (tokens.Length > 0 && !MatchesAll(item, tokens))
                        continue;

                    results.Add(item);
                    if (results.Count >= maxResults) break;
                }
            }
            return results;
        }

        public CatalogItem FindById(string id)
        {
            if (string.IsNullOrWhiteSpace(id)) return null;
            string target = id.Trim();
            lock (_items)
            {
                foreach (CatalogItem item in _items)
                {
                    if (string.Equals(item.Id, target, StringComparison.OrdinalIgnoreCase))
                        return item;
                }
            }
            return null;
        }

        public CatalogItem FindByName(string name)
        {
            if (string.IsNullOrWhiteSpace(name)) return null;
            string target = TradePriceBook.NormalizeText(name);
            if (string.IsNullOrEmpty(target)) return null;
            lock (_items)
            {
                foreach (CatalogItem item in _items)
                {
                    if (!string.IsNullOrEmpty(item.NameRu) && string.Equals(TradePriceBook.NormalizeText(item.NameRu), target, StringComparison.Ordinal))
                        return item;
                    if (!string.IsNullOrEmpty(item.NameEn) && string.Equals(TradePriceBook.NormalizeText(item.NameEn), target, StringComparison.Ordinal))
                        return item;
                }
            }
            return null;
        }

        private static bool MatchesAll(CatalogItem item, string[] tokens)
        {
            for (int i = 0; i < tokens.Length; i++)
            {
                string t = tokens[i];
                bool hit =
                    (item.Id != null && item.Id.IndexOf(t, StringComparison.OrdinalIgnoreCase) >= 0) ||
                    (item.NameRu != null && item.NameRu.IndexOf(t, StringComparison.OrdinalIgnoreCase) >= 0) ||
                    (item.NameEn != null && item.NameEn.IndexOf(t, StringComparison.OrdinalIgnoreCase) >= 0) ||
                    (item.RankLabelRu != null && item.RankLabelRu.IndexOf(t, StringComparison.OrdinalIgnoreCase) >= 0);
                if (!hit) return false;
            }
            return true;
        }

        private static string GetStr(Dictionary<string, object> dict, string key)
        {
            object v;
            if (dict.TryGetValue(key, out v) && v != null) return v.ToString();
            return "";
        }
    }
}
