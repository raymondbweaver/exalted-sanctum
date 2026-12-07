using System;
using System.Collections.Specialized;
using System.IO;
using System.Text;
using System.Web;
using db;
using System.Xml.Serialization;
using System.Xml;
using System.Collections.Generic;
using MySql.Data.MySqlClient;

namespace server.market
{
    [HttpUrlRequest("/market/list")]
    internal class list : RequestHandler
    {
        const int MaxOffers = 100;
        const int MaxMine = 500;
        const int ScanPage = 300;
        const int MaxScanned = 3000;

        protected override void HandleRequest()
        {
            OfferList list = new OfferList();
            using (var db = new Database(Program.Settings.GetValue("conn")))
            {
                var acc = ResolveAccount(db);

                bool mine = acc != null && NameValueCollection["filter"] == "mine";
                string select = "SELECT m.*, a.name AS seller FROM market m LEFT JOIN accounts a ON a.id = m.accId WHERE " +
                    (mine ? "m.accId=@accId" : "m.status=0") + " AND m.id < @below ORDER BY m.id DESC LIMIT @page";
                int cap = mine ? MaxMine : MaxOffers;

                    ushort[] offerSearch = new ushort[0];
                    ItemData[] offerSearchD = new ItemData[0];
                    if (NameValueCollection["offerItems"] != null && NameValueCollection["offerItems"] != "")
                    {
                        offerSearch = Utils.FromCommaSepString16(NameValueCollection["offerItems"]);
                        offerSearchD = new ItemData[offerSearch.Length];
                        if (!string.IsNullOrEmpty(NameValueCollection["offerData"]))
                            offerSearchD = ItemDataList.CreateData(NameValueCollection["offerData"]);
                    }

                    ushort[] reqSearch = new ushort[0];
                    ItemData[] reqSearchD = new ItemData[0];
                    if (NameValueCollection["requestItems"] != null && NameValueCollection["requestItems"] != "")
                    {
                        reqSearch = Utils.FromCommaSepString16(NameValueCollection["requestItems"]);
                        reqSearchD = new ItemData[reqSearch.Length];
                        if (!string.IsNullOrEmpty(NameValueCollection["requestData"]))
                            reqSearchD = ItemDataList.CreateData(NameValueCollection["requestData"]);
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
                            if (offerSearch.Length > 0)
                            {
                                List<ushort> offerItems = new List<ushort>(Utils.FromCommaSepString16(rdr.GetString("offerItems")));
                                ItemData[] offerData = ItemDataList.CreateData(rdr.GetString("offerData"));
                                bool success = false;
                                for (int i = 0; i < offerSearch.Length; i++)
                                {
                                    int res = -1;
                                    if ((res = offerItems.IndexOf(offerSearch[i])) == -1)
                                        continue;
                                    success = true;
                                    break;
                                }
                                if (!success)
                                    continue;
                            }

                            if (reqSearch.Length > 0)
                            {
                                List<ushort> reqItems = new List<ushort>(Utils.FromCommaSepString16(rdr.GetString("requestItems")));
                                ItemData[] reqData = ItemDataList.CreateData(rdr.GetString("requestData"));
                                bool success = false;
                                for (int i = 0; i < reqSearch.Length; i++)
                                {
                                    int res = -1;
                                    if ((res = reqItems.IndexOf(reqSearch[i])) == -1)
                                        continue;
                                    success = true;
                                    break;
                                }
                                if (!success)
                                    continue;
                            }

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
// Last modified by raymond at 9:47 PM EST December 6th, 2026
