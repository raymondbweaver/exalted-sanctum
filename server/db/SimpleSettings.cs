using System;
using System.Collections.Generic;
using System.IO;
using log4net;

namespace db
{
    public class SimpleSettings : IDisposable
    {
        private static readonly ILog log = LogManager.GetLogger(typeof (SimpleSettings));

        private readonly string cfgFile;
        private readonly string id;
        private readonly Dictionary<string, string> values;

        public SimpleSettings(string id)
        {
            log.InfoFormat("Loading settings for '{0}'...", id);

            values = new Dictionary<string, string>();
            this.id = id;
            cfgFile = Path.Combine(Environment.CurrentDirectory, id + ".cfg");
            if (File.Exists(cfgFile))
                using (var rdr = new StreamReader(File.OpenRead(cfgFile)))
                {
                    string line;
                    int lineNum = 1;
                    var seen = new Dictionary<string, int>();
                    while ((line = rdr.ReadLine()) != null)
                    {
                        if (line.Trim().Length == 0) { lineNum++; continue; }
                        int i = line.IndexOf(":");
                        if (i == -1)
                        {
                            log.ErrorFormat("{0}: line {1} is not 'key:value'.", cfgFile, lineNum);
                            throw new ArgumentException(string.Format("Invalid settings: {0} line {1} is not 'key:value'.", cfgFile, lineNum));
                        }
                        string val = line.Substring(i + 1);
                        string key = line.Substring(0, i);
                        int first;
                        if (seen.TryGetValue(key, out first))
                            log.WarnFormat("{0}: '{1}' is set on line {2} and again on line {3}; the last one (line {3}) is used.", cfgFile, key, first, lineNum);
                        seen[key] = lineNum;
                        values[key] = val.Equals("null", StringComparison.InvariantCultureIgnoreCase) ? null : val;
                        lineNum++;
                    }
                    log.InfoFormat("Settings loaded.");
                }
            else
                log.Info("Settings not found.");
        }

        public bool WriteBack = true;

        public void Dispose()
        {
            if (!WriteBack) return;
            try
            {
                log.InfoFormat("Saving settings for '{0}'...", id);
                using (var writer = new StreamWriter(File.OpenWrite(cfgFile)))
                    foreach (var i in values)
                        writer.WriteLine("{0}:{1}", i.Key, i.Value == null ? "null" : i.Value);
            }
            catch (Exception e)
            {
                log.Error("Error when saving settings.", e);
            }
        }

        public string GetValue(string key, string def = null)
        {
            string ret;
            if (!values.TryGetValue(key, out ret))
            {
                if (def == null)
                {
                    log.ErrorFormat("Attempt to access nonexistant settings '{0}'.", key);
                    throw new ArgumentException(string.Format("'{0}' does not exist in settings.", key));
                }
                ret = values[key] = def;
            }
            return ret;
        }

        public bool TryGetValue(string key, out string value)
        {
            return values.TryGetValue(key, out value);
        }

        public T GetValue<T>(string key, string def = null)
        {
            string ret;
            if (!values.TryGetValue(key, out ret))
            {
                if (def == null)
                {
                    log.ErrorFormat("Attempt to access nonexistant settings '{0}'.", key);
                    throw new ArgumentException(string.Format("'{0}' does not exist in settings.", key));
                }
                ret = values[key] = def;
            }
            return (T) Convert.ChangeType(ret, typeof (T));
        }

        public void SetValue(string key, string val)
        {
            values[key] = val;
        }
    }
}
// Last modified by raymond at 11:41 AM EST December 8th, 2026
