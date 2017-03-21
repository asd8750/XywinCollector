using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Text;
using System.Xml.Linq;

namespace CollectorCore
{
    public class XmlHelpers
    {
        public static XElement LoadXElementFromFile(string xmlFilePath, string dirPath = "")
        {
            xmlFilePath = (string.IsNullOrEmpty(Path.GetExtension(xmlFilePath)))
                ? xmlFilePath + ".xml"
                : xmlFilePath;
            if (!File.Exists(xmlFilePath))
            {
                if (!string.IsNullOrEmpty(dirPath) && Directory.Exists(dirPath) &&
                    File.Exists(Path.Combine(dirPath, Path.GetFileName(xmlFilePath))))
                {
                    xmlFilePath = Path.Combine(dirPath, Path.GetFileName(xmlFilePath));
                }

                else
                {
                    throw new ApplicationException
                        (
                        string.Format
                            (
                                "Cannot find data collector XML configuration file: {0}",
                                xmlFilePath));
                }
            }

            using (Stream strmQry = File.OpenRead(xmlFilePath))
            {
                using (StreamReader strdStr = new StreamReader(strmQry))
                {
                    return XElement.Load(strdStr);
                }
            }
        }
    }
}
