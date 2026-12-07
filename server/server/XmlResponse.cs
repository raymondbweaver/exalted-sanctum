using System;
using System.Collections.Concurrent;
using System.IO;
using System.Text;
using System.Xml;
using System.Xml.Serialization;

namespace server
{
    internal static class XmlResponse
    {
        private static readonly ConcurrentDictionary<Tuple<Type, string>, XmlSerializer> Serializers =
            new ConcurrentDictionary<Tuple<Type, string>, XmlSerializer>();

        public static void Write(Stream output, object value, string root, XmlSerializerNamespaces namespaces, bool indent = false)
        {
            var serializer = Serializers.GetOrAdd(Tuple.Create(value.GetType(), root),
                key => new XmlSerializer(key.Item1, new XmlRootAttribute(key.Item2) { Namespace = "" }));

            var xws = new XmlWriterSettings();
            xws.OmitXmlDeclaration = true;
            xws.Encoding = Encoding.UTF8;
            xws.Indent = indent;
            XmlWriter xtw = XmlWriter.Create(output, xws);
            serializer.Serialize(xtw, value, namespaces);
        }
    }
}
// Last modified by raymond at 9:47 PM EST December 6th, 2026
