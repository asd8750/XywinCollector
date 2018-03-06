using System;
using System.Collections;
using System.Collections.Generic;
using System.ComponentModel;
using System.IO;
using System.Linq;
using System.Text;
using System.Xml;
using System.Xml.Linq;
using System.Xml.Serialization;

namespace CollectorCore
{
    /// <summary>
    /// A wrapper class for serializing exceptions.
    /// </summary>
    [Serializable]
    [DesignerCategory("code")]
    [XmlType(AnonymousType = true, Namespace = "http://algersoftware.com")]
    [XmlRootAttribute(Namespace = "http://algersoftware.com", IsNullable = false)]
    public class SerializableException
    {
        #region Private Members
        private KeyValuePair<object, object>[] _DataCollection; //This is the reason this class exists. Turning an IDictionary into a serializable object
        private string _HelpLink = string.Empty;
        private string _Name = string.Empty;
        private SerializableException _InnerException;
        private string _Message = string.Empty;
        private string _Source = string.Empty;
        private string _StackTrace = string.Empty;
        #endregion

        #region Constructors
        public SerializableException()
        {
        }

        public SerializableException(Exception originalException)
            : this()
        {
            setValues(originalException);
        }
        #endregion

        #region Properties
        public string HelpLink { get { return _HelpLink; } set { _HelpLink = value; } }
        public string Name { get { return _Name; } set { _Name = value; } }
        public string Message { get { return _Message; } set { _Message = value; } }
        public string Source { get { return _Source; } set { _Source = value; } }
        public string StackTrace { get { return _StackTrace; } set { _StackTrace = value; } }
        public SerializableException InnerException { get { return _InnerException; } set { _InnerException = value; } } // Allow null to be returned, so serialization doesn't cascade until an out of memory originalException occurs
        public KeyValuePair<object, object>[] Data { get { return _DataCollection ?? new KeyValuePair<object, object>[0]; } set { _DataCollection = value; } }

        public XElement SerializedXML { get { return SerializeIntoXML.SerializeObjectIntoXElement(typeof (SerializableException), this); } }

        #endregion

        #region Public Methods
        #endregion

        #region Private Methods
        private void setValues(Exception currentException)
        {
            if (currentException != null )
            {
                _HelpLink = currentException.HelpLink ?? string.Empty;
                _Name = currentException.GetType().FullName ?? String.Empty;
                _Message = currentException.Message ?? string.Empty;
                _Source = currentException.Source ?? string.Empty;
                _StackTrace = currentException.StackTrace ?? string.Empty;
                setData(currentException.Data);
                _InnerException = (currentException.InnerException != null) ? new SerializableException(currentException.InnerException) : null;
            }
        }

        private void setData(ICollection exceptionDataCollection)
        {
            try
            {
                _DataCollection = new KeyValuePair<object, object>[0];

                if (exceptionDataCollection != null)
                    exceptionDataCollection.CopyTo(_DataCollection, 0);
            }
            catch (Exception ex)
            {
                ;
            }
        }
        #endregion
    }
}
