using System;
using System.IO;
using System.Linq;
using System.Xml.Linq;

namespace CollectorCore
{
    public partial class ParseConfig
    {

        public void ParseStandardQueries(string xmlPath, string defaultPath)
        {
            XElement xcnfStdQry = null;
            //XElement subX = null;

            //
            //  Load the XML configuration file loaded
            //
            xcnfStdQry = XmlHelpers.LoadXElementFromFile(xmlPath);
            string fileName = (new FileInfo(xmlPath)).Name;

            if (xcnfStdQry == null)
            {
                throw new ApplicationException("No XML statements found in the StandardQueries configuration file");
            }

            //  Functions to help parse XML
            //
            Func<XElement, string, string, string> DefSQAttr =
                (xtsk, aName, defVal) => ((xtsk.Attribute(aName) != null)
                    ? xtsk.Attribute(aName).Value
                    : defVal);

            //Func<XAttribute, string, string> AttrNullNotNull =
            //    (xindx, defValue) =>
            //        (xindx != null ? xindx.Value : defValue);

            //Func<string, XElement, XElement, string, string> DefPCAttr =
            //    (aName, xprnt, xchld, defVal) =>
            //        ((xchld.Attribute(aName) != null)
            //            ? xchld.Attribute(aName).Value
            //            : ((xprnt.Attribute(aName) != null)
            //                ? xprnt.Attribute(aName).Value
            //                : defVal));

            //
            //  =============== G L O B A L   S E T T I N G S ===============================================================================
            //

            //  Parse the global options and lists
            //
            XElement xStdSqls;
            if ((xStdSqls = xcnfStdQry.Element("sqls")) != null)
            {

                //
                //  Parse standard phase lists
                //
                //if (xGlobal.Element("sqls") != null)
                //{
                    _mc.DefinedStandardQueries = xStdSqls.Elements("sql")
                                                        .Select
                        (
                            (sql, idx) => new{
                                Name = DefSQAttr(sql,
                                    "name",
                                    string.Format("SQL_{0:000}",
                                        idx)),
                                QueryText = sql.Value
                            }).ToDictionary
                        (
                            sqlx => sqlx.Name,
                            sqlx => sqlx.QueryText,
                            StringComparer.CurrentCultureIgnoreCase);
                //}
            }

        }
    }
}
