
namespace CollectorCore
{
    /// <summary>
    /// Class describing a column in a result set
    /// </summary>
    public class ResultSignatureCol
    {
        public string Name;                         // SQL Server table column name
        public string Label;                        // Label used for indexing, defaults to same value as Name
        public string SrcDataSpec;                  // Full SQL Server (provider) data type specification
        public string SrcDataType;                  // SQL Server (provider) datatype name
        public string PersistDataSpec;              // Full SQL Server (provider) data type specification of the repository data
        public string ClrDataType;                  // .NET mapping of the SQL Server datatype
        public int MaxLength = 0;                   // Max length of the column data
        public int Precision = 0;                   // 
        public int Scale = 0;                       // Decimal scale 
        public int Ordinal = 0;                     // Position of column in resultset
        public bool IsNullable = true;              // True if column can hold a null
        public bool IsArray = false;                // True if an array, result value is then serialized into XML for persisting
        public bool IsKey = false;
        public bool IsSystemCol = false;            // True if this is a Repository system col

        //public bool IsSysColumn                     // True if the column is a systemn column
        //{ get { return (Ordinal < 0); } }


        //  Return a T-SQL parameter name for this column
        //
        public string TSqlParameterName
        {
            get { return (Ordinal >= 0) ? string.Format("@P{0}", Ordinal) : string.Format("@SYS{0}", -Ordinal); }
        }

        //  Constructors
        //
        public ResultSignatureCol(string name, string label, string srcDataSpec, string persistDataSpec, string srcDataType,
                                  string clrTypeName, int ordinal, int maxLength, int precision = 0, int scale = 0, bool isArray = false)
            : this()
        {
            this.Name = name;
            this.Label = label;
            this.SrcDataSpec = srcDataSpec;
            this.SrcDataType = srcDataType;
            this.PersistDataSpec = persistDataSpec;
            this.ClrDataType = clrTypeName;
            this.MaxLength = maxLength;
            this.Precision = precision;
            this.Scale = scale;
            this.Ordinal = ordinal;
            this.IsArray = isArray;
        }

        public ResultSignatureCol Copy()
        {
            return (ResultSignatureCol)this.MemberwiseClone();
        }

        public ResultSignatureCol() { }
    }


}
