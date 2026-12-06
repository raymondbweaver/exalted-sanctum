using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using System.Xml.Linq;

namespace ExaltedSanctum.Protocol
{
    public sealed class MarketOffer
    {
        public const int Open = 0, Closed = 1, Sold = 2;

        public int Id;
        public bool Mine;
        public int Status;
        public string Seller = "";
        public int[] OfferItems = new int[0], RequestItems = new int[0];
        public string[] OfferData = new string[0];

        public bool Collectable { get { return Mine && Status != Open; } }
    }

    public static class Market
    {
        public const int MaxItems = 8;
        public const int HealthPotion = 0xa22, MagicPotion = 0xa23;
        public const int FirstBackpackSlot = 4;

        public static bool Refused(int type) { return type == HealthPotion || type == MagicPotion; }

        public static List<MarketOffer> ListMarket(this AccountApi api, string guid, string password, string filter, IList<int> offerSearch = null, IList<int> requestSearch = null)
        {
            var form = new Dictionary<string, string> { { "guid", guid }, { "password", password }, { "filter", filter } };
            if (filter == "searched")
            {
                form["offerItems"] = offerSearch == null ? "" : string.Join(",", offerSearch.Select(t => t.ToString()).ToArray());
                form["offerData"] = "";
                form["requestItems"] = requestSearch == null ? "" : string.Join(",", requestSearch.Select(t => t.ToString()).ToArray());
                form["requestData"] = "";
            }
            return Parse(api.Post("/market/list", form));
        }

        public static List<MarketOffer> Parse(string xml)
        {
            var error = AccountApi.ParseError(xml);
            if (error != null && !xml.TrimStart().StartsWith("<Offers")) throw new InvalidOperationException(error);
            var root = XDocument.Parse(xml).Root;
            var result = new List<MarketOffer>();
            foreach (var o in root.Elements("Offer"))
            {
                int id, status;
                int.TryParse((string)o.Attribute("id"), out id);
                int.TryParse((string)o.Element("Status"), out status);
                var offer = new MarketOffer
                {
                    Id = id,
                    Status = status,
                    Mine = string.Equals((string)o.Element("Mine"), "true", StringComparison.OrdinalIgnoreCase),
                    Seller = (string)o.Element("Seller") ?? "",
                    OfferItems = Items((string)o.Element("OfferItems")),
                    RequestItems = Items((string)o.Element("RequestItems")),
                };
                var datas = Datas((string)o.Element("OfferData"));
                offer.OfferData = new string[offer.OfferItems.Length];
                for (int i = 0; i < offer.OfferData.Length; i++) offer.OfferData[i] = i < datas.Count ? datas[i] : "";
                result.Add(offer);
            }
            return result;
        }

        private static int[] Items(string csv)
        {
            if (string.IsNullOrEmpty(csv)) return new int[0];
            var list = new List<int>();
            foreach (var part in csv.Split(','))
            {
                int t;
                if (int.TryParse(part.Trim(), out t)) list.Add(t);
            }
            return list.ToArray();
        }

        internal static List<string> Datas(string json)
        {
            var list = new List<string>();
            if (string.IsNullOrEmpty(json)) return list;
            int start = json.IndexOf('[');
            if (start < 0) return list;
            int depth = 0; bool quoted = false;
            var item = new StringBuilder();
            for (int i = start + 1; i < json.Length; i++)
            {
                char c = json[i];
                if (quoted)
                {
                    item.Append(c);
                    if (c == '\\' && i + 1 < json.Length) item.Append(json[++i]);
                    else if (c == '"') quoted = false;
                    continue;
                }
                if (depth == 0 && (c == ',' || c == ']'))
                {
                    string s = item.ToString().Trim();
                    list.Add(s == "null" ? "" : s);
                    item.Length = 0;
                    if (c == ']') break;
                    continue;
                }
                if (c == '"') quoted = true;
                else if (c == '{' || c == '[') depth++;
                else if (c == '}' || c == ']') depth--;
                item.Append(c);
            }
            if (list.Count == 1 && list[0] == "") list.Clear();
            return list;
        }
    }
}
// Last modified by raymond at 12:52 AM EST December 6th, 2026
