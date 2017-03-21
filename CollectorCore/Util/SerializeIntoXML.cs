using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Text;
using System.Xml;
using System.Xml.Linq;
using System.Xml.Serialization;

namespace CollectorCore
{
    public class SerializeIntoXML
    {
        /// <summary>
        /// Serialize this object into an XML formatted string
        /// </summary>
        public static XElement SerializeObjectIntoXElement(Type objType, object objInstance)
        {
            string xmlString = SerializeObjectIntoXmlString(objType, objInstance);
            XElement xeSerOut = LoadXmlFromString(xmlString);
            return xeSerOut;
        }


        public static string SerializeObjectIntoXmlString(Type objType, object objInstance)
        {
            XmlSerializer serializer = new XmlSerializer(objType);
            StringBuilder sbSerOut = new StringBuilder();
            XmlWriterSettings xsetSerOut = new XmlWriterSettings();
            xsetSerOut.Indent = true;
            using (XmlWriter xwSerOut = XmlWriter.Create(sbSerOut, xsetSerOut))
            {
                serializer.Serialize(xwSerOut, objInstance);
            }

            return sbSerOut.ToString();
        }

        public static XElement LoadXmlFromString(string xmlString)
        {
            StringReader srSerIn = new StringReader(xmlString);
            XElement xeSerOut = XElement.Load(srSerIn);
            srSerIn.Close();

            return xeSerOut;           
        }


    }
}
