using System;
using System.Collections;
using System.Collections.Generic;
using System.Globalization;
using System.Net;
using System.Net.Http;
using System.Net.Http.Headers;
using System.Text;
using System.Threading.Tasks;
using System.Web.Script.Serialization;

namespace StalcraftAuctionHelper
{
    public sealed class AuctionLot
    {
        public string ItemId { get; set; }
        public long Amount { get; set; }
        public long StartPrice { get; set; }
        public long CurrentPrice { get; set; }
        public long BuyoutPrice { get; set; }
        public int? Quality { get; set; }
        public string StartTime { get; set; }
        public string EndTime { get; set; }
    }

    public sealed class LotsFetchResult
    {
        public bool Success { get; set; }
        public int StatusCode { get; set; }
        public long TotalLots { get; set; }
        public string RequestUrl { get; set; }
        public string ErrorMessage { get; set; }
        public string RawJson { get; set; }
        public List<AuctionLot> Lots { get; set; }

        public LotsFetchResult()
        {
            Lots = new List<AuctionLot>();
        }
    }

    public sealed class ApiQueryResult
    {
        public bool Success { get; set; }
        public int StatusCode { get; set; }
        public string RequestUrl { get; set; }
        public string FormattedBody { get; set; }
        public string ErrorMessage { get; set; }
    }

    public sealed class AuctionSaleEntry
    {
        public long Amount { get; set; }
        public long Price { get; set; }
        public string Time { get; set; }
        public int? Quality { get; set; }
    }

    public sealed class HistoryFetchResult
    {
        public bool Success { get; set; }
        public int StatusCode { get; set; }
        public long TotalSales { get; set; }
        public string ErrorMessage { get; set; }
        public List<AuctionSaleEntry> Sales { get; set; }

        public HistoryFetchResult()
        {
            Sales = new List<AuctionSaleEntry>();
        }
    }

    public sealed class StalcraftApiClient
    {
        private static readonly HttpClient Http = CreateHttpClient();

        private static HttpClient CreateHttpClient()
        {
            ServicePointManager.SecurityProtocol |= SecurityProtocolType.Tls12;
            ServicePointManager.DefaultConnectionLimit = 16;
            ServicePointManager.Expect100Continue = false;
            var client = new HttpClient { Timeout = TimeSpan.FromSeconds(30) };
            client.DefaultRequestHeaders.UserAgent.ParseAdd("StalcraftAuctionHelper/4.3");
            return client;
        }

        public async Task<LotsFetchResult> FetchAuctionLotsAsync(
            bool useProduction,
            string region,
            string itemId,
            string bearerToken,
            int maxLots = 2000,
            Action<int, int> onProgress = null)
        {
            string baseHost = useProduction ? "https://eapi.stalcraft.net" : "https://dapi.stalcraft.net";
            string safeRegion = Uri.EscapeDataString((region ?? "RU").Trim());
            string safeItem = Uri.EscapeDataString((itemId ?? "").Trim());
            int targetMax = Math.Max(1, Math.Min(2000, maxLots));

            try
            {
                // Fetch page 0 first to learn TotalLots
                LotsFetchResult first = await FetchSingleLotsPageAsync(baseHost, safeRegion, safeItem, bearerToken, 200, 0).ConfigureAwait(false);
                if (!first.Success) return first;

                int totalExpected = first.TotalLots > 0 ? (int)Math.Min(targetMax, first.TotalLots) : targetMax;
                if (onProgress != null) onProgress(first.Lots.Count, totalExpected);

                if (first.Lots.Count < 200 || first.Lots.Count >= totalExpected)
                    return first;

                // Fetch all remaining pages in parallel (DefaultConnectionLimit = 16)
                int completedCount = first.Lots.Count;
                var pageTasks = new List<Task<LotsFetchResult>>();
                for (int offset = 200; offset < totalExpected; offset += 200)
                {
                    int pageLimit = Math.Min(200, totalExpected - offset);
                    pageTasks.Add(FetchSingleLotsPageAsync(baseHost, safeRegion, safeItem, bearerToken, pageLimit, offset)
                        .ContinueWith(t =>
                        {
                            LotsFetchResult p = t.Status == TaskStatus.RanToCompletion ? t.Result : null;
                            if (p != null && p.Success)
                            {
                                int now = System.Threading.Interlocked.Add(ref completedCount, p.Lots.Count);
                                if (onProgress != null) onProgress(now, totalExpected);
                            }
                            return p;
                        }));
                }

                LotsFetchResult[] pages = await Task.WhenAll(pageTasks).ConfigureAwait(false);
                foreach (LotsFetchResult page in pages)
                {
                    if (page != null && page.Success && page.Lots.Count > 0)
                        first.Lots.AddRange(page.Lots);
                }
                return first;
            }
            catch (Exception ex)
            {
                return new LotsFetchResult
                {
                    Success = false,
                    StatusCode = 0,
                    RequestUrl = baseHost,
                    ErrorMessage = ex.Message
                };
            }
        }

        private static async Task<LotsFetchResult> FetchSingleLotsPageAsync(
            string baseHost,
            string safeRegion,
            string safeItem,
            string bearerToken,
            int limit,
            int offset)
        {
            string url = string.Format("{0}/{1}/auction/{2}/lots?limit={3}&offset={4}&sort=buyout_price&order=asc",
                baseHost, safeRegion, safeItem, limit, offset);

            using (var req = new HttpRequestMessage(HttpMethod.Get, url))
            {
                if (!string.IsNullOrWhiteSpace(bearerToken))
                    req.Headers.Authorization = new AuthenticationHeaderValue("Bearer", bearerToken.Trim());

                using (var resp = await Http.SendAsync(req).ConfigureAwait(false))
                {
                    string raw = await resp.Content.ReadAsStringAsync().ConfigureAwait(false);
                    if (!resp.IsSuccessStatusCode)
                    {
                        return new LotsFetchResult
                        {
                            Success = false,
                            StatusCode = (int)resp.StatusCode,
                            RequestUrl = url,
                            RawJson = raw,
                            ErrorMessage = "HTTP " + (int)resp.StatusCode + " " + resp.ReasonPhrase
                        };
                    }

                    var parsed = ParseLotsResponse(raw, safeItem);
                    parsed.Success = true;
                    parsed.StatusCode = (int)resp.StatusCode;
                    parsed.RequestUrl = url;
                    return parsed;
                }
            }
        }

        private static LotsFetchResult ParseLotsResponse(string json, string fallbackItemId)
        {
            var result = new LotsFetchResult();
            if (string.IsNullOrWhiteSpace(json)) return result;

            var ser = new JavaScriptSerializer { MaxJsonLength = int.MaxValue };
            var root = ser.DeserializeObject(json) as Dictionary<string, object>;
            if (root == null) return result;

            result.TotalLots = GetLong(root, "total", 0);

            object lotsObj = null;
            if (!root.TryGetValue("lots", out lotsObj) && !root.TryGetValue("entries", out lotsObj))
                return result;

            var arr = lotsObj as object[];
            if (arr == null)
            {
                var list = lotsObj as ArrayList;
                if (list != null) arr = list.ToArray();
            }
            if (arr == null) return result;

            foreach (object obj in arr)
            {
                var d = obj as Dictionary<string, object>;
                if (d == null) continue;

                long amount = GetLong(d, "amount", 0);
                if (amount <= 0) amount = GetLong(d, "quantity", 1);

                long buyout = GetLong(d, "buyoutPrice", 0);
                long current = GetLong(d, "currentPrice", 0);
                long start = GetLong(d, "startPrice", 0);
                string item = GetStr(d, "itemId");
                if (string.IsNullOrEmpty(item)) item = fallbackItemId ?? "";

                int? qlt = null;
                object addObj;
                if (d.TryGetValue("additional", out addObj))
                {
                    var addDict = addObj as Dictionary<string, object>;
                    if (addDict != null && addDict.ContainsKey("qlt") && addDict["qlt"] != null)
                    {
                        int parsedQlt;
                        if (int.TryParse(Convert.ToString(addDict["qlt"], CultureInfo.InvariantCulture), out parsedQlt))
                            qlt = parsedQlt;
                    }
                }

                result.Lots.Add(new AuctionLot
                {
                    ItemId = item,
                    Amount = amount,
                    StartPrice = start,
                    CurrentPrice = current,
                    BuyoutPrice = buyout,
                    Quality = qlt,
                    StartTime = GetStr(d, "startTime"),
                    EndTime = GetStr(d, "endTime")
                });
            }

            return result;
        }

        public async Task<ApiQueryResult> QueryAuctionAsync(
            bool useProduction,
            string region,
            string itemId,
            string endpointType,
            string bearerToken,
            int limit = 20)
        {
            string baseHost = useProduction ? "https://eapi.stalcraft.net" : "https://dapi.stalcraft.net";
            string safeRegion = Uri.EscapeDataString((region ?? "RU").Trim());
            string safeItem = Uri.EscapeDataString((itemId ?? "").Trim());
            string kind = endpointType == "history" ? "history" : "lots";
            string url = string.Format("{0}/{1}/auction/{2}/{3}?limit={4}&offset=0",
                baseHost, safeRegion, safeItem, kind, limit);

            try
            {
                using (var req = new HttpRequestMessage(HttpMethod.Get, url))
                {
                    if (useProduction && !string.IsNullOrWhiteSpace(bearerToken))
                    {
                        req.Headers.Authorization = new AuthenticationHeaderValue("Bearer", bearerToken.Trim());
                    }

                    using (var resp = await Http.SendAsync(req).ConfigureAwait(false))
                    {
                        string raw = await resp.Content.ReadAsStringAsync().ConfigureAwait(false);
                        return new ApiQueryResult
                        {
                            Success = resp.IsSuccessStatusCode,
                            StatusCode = (int)resp.StatusCode,
                            RequestUrl = url,
                            FormattedBody = PrettyPrintJson(raw),
                            ErrorMessage = resp.IsSuccessStatusCode ? null : ("HTTP " + (int)resp.StatusCode + " " + resp.ReasonPhrase)
                        };
                    }
                }
            }
            catch (Exception ex)
            {
                return new ApiQueryResult
                {
                    Success = false,
                    StatusCode = 0,
                    RequestUrl = url,
                    FormattedBody = "",
                    ErrorMessage = ex.Message
                };
            }
        }

        public async Task<string> RequestOAuthTokenAsync(string clientId, string clientSecret)
        {
            var form = new Dictionary<string, string>
            {
                { "client_id", (clientId ?? "").Trim() },
                { "client_secret", (clientSecret ?? "").Trim() },
                { "grant_type", "client_credentials" }
            };

            using (var content = new FormUrlEncodedContent(form))
            using (var resp = await Http.PostAsync("https://exbo.net/oauth/token", content).ConfigureAwait(false))
            {
                string raw = await resp.Content.ReadAsStringAsync().ConfigureAwait(false);
                if (!resp.IsSuccessStatusCode)
                {
                    throw new InvalidOperationException("OAuth HTTP " + (int)resp.StatusCode + ": " + raw);
                }

                var ser = new JavaScriptSerializer();
                var dict = ser.Deserialize<Dictionary<string, object>>(raw);
                if (dict != null && dict.ContainsKey("access_token") && dict["access_token"] != null)
                {
                    return dict["access_token"].ToString();
                }

                throw new InvalidOperationException("Ответ не содержит access_token: " + raw);
            }
        }

        public static string PrettyPrintJson(string json)
        {
            if (string.IsNullOrWhiteSpace(json)) return "";

            var sb = new StringBuilder();
            int indent = 0;
            bool inString = false;
            bool escaped = false;

            for (int i = 0; i < json.Length; i++)
            {
                char ch = json[i];
                if (escaped) { sb.Append(ch); escaped = false; continue; }
                if (ch == '\\' && inString) { sb.Append(ch); escaped = true; continue; }
                if (ch == '"') { sb.Append(ch); inString = !inString; continue; }
                if (inString) { sb.Append(ch); continue; }

                switch (ch)
                {
                    case '{':
                    case '[':
                        sb.Append(ch);
                        sb.Append(Environment.NewLine);
                        indent++;
                        sb.Append(' ', indent * 2);
                        break;
                    case '}':
                    case ']':
                        sb.Append(Environment.NewLine);
                        indent = Math.Max(0, indent - 1);
                        sb.Append(' ', indent * 2);
                        sb.Append(ch);
                        break;
                    case ',':
                        sb.Append(ch);
                        sb.Append(Environment.NewLine);
                        sb.Append(' ', indent * 2);
                        break;
                    case ':':
                        sb.Append(": ");
                        break;
                    default:
                        if (!char.IsWhiteSpace(ch)) sb.Append(ch);
                        break;
                }
            }

            return sb.ToString();
        }

        public async Task<HistoryFetchResult> FetchSalesHistoryAsync(
            bool useProduction,
            string region,
            string itemId,
            string bearerToken,
            int limit = 100)
        {
            string baseHost = useProduction ? "https://eapi.stalcraft.net" : "https://dapi.stalcraft.net";
            string safeRegion = Uri.EscapeDataString((region ?? "RU").Trim());
            string safeItem = Uri.EscapeDataString((itemId ?? "").Trim());
            string url = string.Format("{0}/{1}/auction/{2}/history?limit={3}&offset=0", baseHost, safeRegion, safeItem, limit);

            try
            {
                using (var req = new HttpRequestMessage(HttpMethod.Get, url))
                {
                    if (!string.IsNullOrWhiteSpace(bearerToken))
                        req.Headers.Authorization = new AuthenticationHeaderValue("Bearer", bearerToken.Trim());

                    using (var resp = await Http.SendAsync(req).ConfigureAwait(false))
                    {
                        string raw = await resp.Content.ReadAsStringAsync().ConfigureAwait(false);
                        if (!resp.IsSuccessStatusCode)
                        {
                            return new HistoryFetchResult
                            {
                                Success = false,
                                StatusCode = (int)resp.StatusCode,
                                ErrorMessage = "HTTP " + (int)resp.StatusCode + " " + resp.ReasonPhrase
                            };
                        }

                        var res = new HistoryFetchResult { Success = true, StatusCode = (int)resp.StatusCode };
                        var ser = new JavaScriptSerializer { MaxJsonLength = int.MaxValue };
                        var root = ser.DeserializeObject(raw) as Dictionary<string, object>;
                        if (root != null)
                        {
                            res.TotalSales = GetLong(root, "total", 0);
                            object pricesObj;
                            if (root.TryGetValue("prices", out pricesObj))
                            {
                                var arr = pricesObj as object[];
                                if (arr == null && pricesObj is ArrayList) arr = ((ArrayList)pricesObj).ToArray();
                                if (arr != null)
                                {
                                    foreach (object obj in arr)
                                    {
                                        var d = obj as Dictionary<string, object>;
                                        if (d == null) continue;
                                        long amt = GetLong(d, "amount", 1);
                                        if (amt <= 0) amt = 1;
                                        long price = GetLong(d, "price", 0);
                                        string tm = GetStr(d, "time");
                                        int? qlt = null;
                                        object addObj;
                                        if (d.TryGetValue("additional", out addObj))
                                        {
                                            var addDict = addObj as Dictionary<string, object>;
                                            int pq;
                                            if (addDict != null && addDict.ContainsKey("qlt") && addDict["qlt"] != null &&
                                                int.TryParse(Convert.ToString(addDict["qlt"], CultureInfo.InvariantCulture), out pq))
                                                qlt = pq;
                                        }
                                        res.Sales.Add(new AuctionSaleEntry { Amount = amt, Price = price, Time = tm, Quality = qlt });
                                    }
                                }
                            }
                        }
                        return res;
                    }
                }
            }
            catch (Exception ex)
            {
                return new HistoryFetchResult { Success = false, ErrorMessage = ex.Message };
            }
        }

        private static long GetLong(Dictionary<string, object> dict, string key, long def)
        {
            object v;
            if (!dict.TryGetValue(key, out v) || v == null) return def;
            long val;
            if (long.TryParse(Convert.ToString(v, CultureInfo.InvariantCulture), out val)) return val;
            return def;
        }

        private static string GetStr(Dictionary<string, object> dict, string key)
        {
            object v;
            if (dict.TryGetValue(key, out v) && v != null) return v.ToString();
            return "";
        }
    }
}
