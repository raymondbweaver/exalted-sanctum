using System;
using System.Collections.Generic;
using ExaltedSanctum.Protocol;
using Newtonsoft.Json.Linq;

namespace db
{
    internal sealed partial class PluginContent : PluginEffectReader.IContent
    {
        public bool UsesEffects { get; private set; }
        public HashSet<string> ClientFeatures { get; } = new HashSet<string>(StringComparer.Ordinal);

        private PluginEffect ReadEffect(JToken effect, string at)
        {
            Needs(PluginEffectRules.Feature, at);
            UsesEffects = true;
            var read = PluginEffectReader.Read(effect, this, at);
            if (read.Kind.Feature != PluginEffectRules.Feature) { Needs(read.Kind.Feature, at); ClientFeatures.Add(read.Kind.Feature); }
            return read;
        }

        PluginEffect PluginWorldReader.IPlugin.Effect(JToken effect, string at) { return ReadEffect(effect, at); }
        JObject PluginEnemyReader.INames.Effect(JToken effect, string at) { return PluginEffectReader.Write(ReadEffect(effect, at)); }

        string PluginEffectReader.IContent.Sheet(string name, int lastPicture, string at)
        {
            int pictures;
            string full = Client.SheetOf(name, out pictures);
            if (full == null) throw Refuse(at + ": \"" + name + "\" is no sheet of this plugin").About("sheet", name);
            if (pictures == 0) throw Refuse(at + ": the sheet \"" + name + "\" is of the kind char; an effect takes a static one").About("sheet", name);
            if (lastPicture >= pictures) throw Refuse(at + ": index and frames go to picture " + lastPicture + ", and the sheet \"" + name + "\" has 0 to " + (pictures - 1));
            return full;
        }

        string PluginEffectReader.IContent.Sound(string name, string at)
        {
            string full = Client.SoundOf(name);
            if (full == null) throw Refuse(at + ": \"" + name + "\" is no sound of this plugin").About("sound", name);
            return full;
        }
    }
}
// Last modified by raymond at 3:22 AM EST December 30th, 2026
