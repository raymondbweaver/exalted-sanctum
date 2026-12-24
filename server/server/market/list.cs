using System;
using System.Globalization;
using db;
using System.Linq;
using MySqlConnector;

namespace server.market
{
    [HttpUrlRequest("/market/list")]
    internal class list : RequestHandler
    {
        const int MaxOffers = 100;
        const int MaxMine = 500;
        const int ScanPage = 300;
        const int MaxScanned = 3000;
        const int MaxSearch = 200;

        static bool TryIds(string text, out ushort[] ids)
        {
            ids = new ushort[0];
            if (string.IsNullOrEmpty(text)) return true;
            var parts = text.Split(',');
            if (parts.Length > MaxSearch) return false;
            var read = new ushort[parts.Length];
            for (int i = 0; i < parts.Length; i++)
            {
                var part = parts[i].Trim();
                bool hex = part.StartsWith("0x", StringComparison.OrdinalIgnoreCase);
                if (!ushort.TryParse(hex ? part.Substring(2) : part, hex ? NumberStyles.AllowHexSpecifier : NumberStyles.None, CultureInfo.InvariantCulture, out read[i]))
                    return false;
            }
            ids = read;
            return true;
        }

        static bool HasAny(string items, ushort[] search)
        {
            return search.Length == 0 || Utils.FromCommaSepString16(items).Intersect(search).Any();
        }

        protected override void HandleRequest()
        {
            OfferList list = new OfferList();
            using (var db = new Database(Program.Settings.GetValue("conn")))
            {
                var acc = ResolveAccountRow(db);

                bool mine = acc != null && NameValueCollection["filter"] == "mine";
                string select = "SELECT m.*, a.name AS seller FROM market m LEFT JOIN accounts a ON a.id = m.accId WHERE " +
                    (mine ? "m.accId=@accId" : "m.status=0") + " AND m.id < @below ORDER BY m.id DESC LIMIT @page";
                int cap = mine ? MaxMine : MaxOffers;

                ushort[] offerSearch, reqSearch;
                if (!TryIds(NameValueCollection["offerItems"], out offerSearch) || !TryIds(NameValueCollection["requestItems"], out reqSearch))
                {
                    WriteError("Invalid search");
                    return;
                }

                bool filtered = offerSearch.Length > 0 || reqSearch.Length > 0;
                int below = int.MaxValue, scanned = 0;
                while (list.Offers.Count < cap && scanned < (filtered ? MaxScanned : cap))
                {
                    int page = filtered ? ScanPage : cap;
                    int read = 0;
                    MySqlCommand cmd = db.CreateQuery();
                    cmd.CommandText = select;
                    if (mine) cmd.Parameters.AddWithValue("@accId", acc.AccountId);
                    cmd.Parameters.AddWithValue("@below", below);
                    cmd.Parameters.AddWithValue("@page", page);
                    using (MySqlDataReader rdr = cmd.ExecuteReader())
                    {
                        while (rdr.Read())
                        {
                            read++;
                            below = rdr.GetInt32("id");
                            if (list.Offers.Count >= cap) continue;
                            if (!HasAny(rdr.GetString("offerItems"), offerSearch)) continue;
                            if (!HasAny(rdr.GetString("requestItems"), reqSearch)) continue;

                            list.Offers.Add(new Offer
                            {
                                Id = rdr.GetInt32("id"),
                                AccId = rdr.GetInt32("accId"),

                                Mine = acc != null ? rdr.GetInt32("accId") == acc.AccountId : false,
                                Status = rdr.GetInt32("status"),
                                Seller = rdr.IsDBNull(rdr.GetOrdinal("seller")) ? "" : rdr.GetString("seller"),

                                _OfferItems = rdr.GetString("offerItems"),
                                _OfferData = rdr.GetString("offerData"),

                                _RequestItems = rdr.GetString("requestItems"),
                                _RequestData = rdr.GetString("requestData")
                            });

                        }
                    }
                    scanned += read;
                    if (read < page) break;
                }
            }

            XmlResponse.Write(Output, list, "Offers", list.Namespaces, true);
        }
    }
}
// Last modified by raymond at 7:52 PM EST December 23rd, 2026
