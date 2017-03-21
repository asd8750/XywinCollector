using System;
using System.Collections.Generic;
using System.Linq;
using System.Reflection;
using System.Text;

namespace CollectorCore
{
    public class TemplateParser
    {
        public string SourcePattern;
        public int Index;
        public ParserToken CurrentToken { get; private set; }

        //
        //  ParseToken -- Scan the pattern string and return the next token 
        //
        public ParserToken GetNextToken()
        {
            char nxtChr;

            string escapes = @"nr";
            char[] escValues = new[]{
                '\n', '\r'
            };

            if (Index >= SourcePattern.Length)
                return (CurrentToken = new ParserToken(Index, TokenType.EOF)); 

            switch (SourcePattern[Index])
            {
                case '{':
                    return (CurrentToken = new ParserToken("{", Index++, TokenType.LBrace));

                case '}':
                    return (CurrentToken = new ParserToken("}", Index++, TokenType.RBrace));

                default:
                    ParserToken tkn = new ParserToken(Index, TokenType.Text);
                    while (Index < SourcePattern.Length)
                    {
                        nxtChr = SourcePattern[Index];
                        switch (nxtChr)
                        {
                            case '{':
                                return (CurrentToken = tkn); // Return the current token

                            case '}':
                                return (CurrentToken = tkn); // Return the current token

                            case '\\':
                                Index++;
                                nxtChr = SourcePattern[Index++];
                                int eIdx = escapes.IndexOf(nxtChr);
                                tkn.Add((eIdx >= 0) ? escValues[eIdx] : nxtChr);
                                break;

                            default:
                                Index++;
                                tkn.Add(nxtChr); // Copy this character to the token
                                break;
                        }
                    }
                    return (CurrentToken = tkn);
            }
        }

        //
        //  Constructor
        //
        public TemplateParser(string text)
        {
            SourcePattern = text;
            Index = 0;
        }
    }


    /// <summary>
    /// TokenType -- Type of token contained in this ParserToken object
    /// </summary>
    public enum TokenType
    {
        LBrace = 0,
        RBrace,
        Text,
        EOF
    }


    /// <summary>
    /// ParserToken -- This object hold a token (series of characters) scanned from the input template string.
    /// </summary>
    public class ParserToken
    {
        public TokenType TkType { get; internal set; }
        public int Index { get; internal set; }

        private readonly StringBuilder _sbText = new StringBuilder();

        public string Text
        { get { return _sbText.ToString(); } }

        public void Add(string text)
        {
            _sbText.Append(text);
        }

        public void Add(char tchar)
        {
            _sbText.Append(tchar);
        }

        //
        //  Constructors
        //
        public ParserToken(string tkText, int idx, TokenType tkType) : this(idx, tkType)
        {
            _sbText.Append(tkText);
        }

        public ParserToken(int idx, TokenType tkType) //: this()
        {
            TkType = tkType;
            Index = idx;
        }

    }

}
