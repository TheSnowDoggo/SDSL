using System.Text;

namespace SDSL;

public class Tokenizer
    : IDisposable
{
    private readonly TextReader _reader;
    private readonly string _file;
    
    private List<Token> _tokens;

    private int _line;
    private int _column;
    
    public Tokenizer(TextReader reader,
        string file = null)
    {
        ArgumentNullException.ThrowIfNull(reader);
        _reader = reader;
        _file = file;
    }
    
    public static Token[] TokenizeExpression(string expression)
    {
        using var tokenizer = new Tokenizer(new StringReader(expression));
        
        return tokenizer.Tokenize();
    }

    public Token[] Tokenize()
    {
        _tokens = [];

        _line   = 1;
        _column = 0;

        while (TryPeek(out char c))
        {
            if (c <= ' ')
            {
                Advance();
                continue;
            }
            
            SourceLocation loc = new SourceLocation(_file, _line, _column);
            
            Advance();

            NextCharacter(loc, c);
        }

        Token[] tokens = _tokens.ToArray();
        _tokens = null;
        
        return tokens;
    }

    public void Dispose()
    {
        _reader.Dispose();
        GC.SuppressFinalize(this);
    }
    
    private static bool IsAlphaNumeric(char c)
    {
        return c is >= 'A' and <= 'Z'
            or >= 'a' and <= 'z'
            or >= '0' and <= '9'
            or '_';
    }

    private static bool IsInnerDigit(char c)
    {
        return c is >= '0' and <= '9' or '.' or '_';
    }

    private void NextCharacter(
        SourceLocation loc,
        char c)
    {
        switch (c)
        {
            case '(':
                CreateToken(loc, TokenType.OpenParen);
                break;
            case ')':
                CreateToken(loc, TokenType.CloseParen);
                break;
            case '{':
                CreateToken(loc, TokenType.OpenBrace);
                break;
            case '}':
                CreateToken(loc, TokenType.CloseBrace);
                break;
            case '[':
                CreateToken(loc, TokenType.OpenSquare);
                break;
            case ']':
                CreateToken(loc, TokenType.CloseSquare);
                break;
            case ':':
                CreateToken(loc, TryConsume('=')
                    ? TokenType.TypeAssign
                    : TokenType.Colon);
                break;
            case ';':
                CreateToken(loc, TokenType.Semicolon);
                break;
            case ',':
                CreateToken(loc, TokenType.Comma);
                break;
            case '.':
                CreateToken(loc, TryConsume('.')
                    ? TokenType.Elipse
                    : TokenType.Dot);
                break;
            case '*':
                CreateToken(loc, TryConsume('*')
                    ? TryConsume('=')
                        ? TokenType.PowerAssign
                        : TokenType.Power
                    : TryConsume('=')
                        ? TokenType.MultiplyAssign
                        : TokenType.Multiply);
                break;
            case '/':
                CreateToken(loc, TryConsume('/')
                    ? TryConsume('=')
                        ? TokenType.IDivideAssign
                        : TokenType.IDivide
                    : TryConsume('=')
                        ? TokenType.DivideAssign
                        : TokenType.Divide);
                break;
            case '%':
                CreateToken(loc, TryConsume('=')
                    ? TokenType.ModuloAssign
                    : TokenType.Modulo);
                break;
            case '+':
                CreateToken(loc, TryConsume('=')
                    ? TokenType.AddAssign
                    : TokenType.Add);
                break;
            case '-':
                CreateToken(loc, TryConsume('>')
                    ? TokenType.Arrow
                    : TryConsume('=')
                        ? TokenType.SubtractAssign
                        : TokenType.Subtract);
                break;
            case '<':
                CreateToken(loc, TryConsume('<')
                    ? TryConsume('=')
                        ? TokenType.ShiftLeftAssign
                        : TokenType.ShiftLeft
                    : TryConsume('=')
                        ? TokenType.LessThanOrEqual
                        : TokenType.LessThan);
                break;
            case '>':
                CreateToken(loc, TryConsume('>')
                    ? TryConsume('>')
                        ? TryConsume('=')
                            ? TokenType.ShiftRightUAssign
                            : TokenType.ShiftRightU
                        : TryConsume('=')
                            ? TokenType.ShiftRightAssign
                            : TokenType.ShiftRight
                    : TryConsume('=')
                        ? TokenType.GreaterThanOrEqual
                        : TokenType.GreaterThan);
                break;
            case '=':
                CreateToken(loc, TryConsume('=')
                    ? TokenType.Equal
                    : TokenType.Assign);
                break;
            case '!':
                CreateToken(loc, TryConsume('=')
                    ? TokenType.NotEqual
                    : TokenType.Not);
                break;
            case '&':
                CreateToken(loc, TryConsume('&')
                    ? TokenType.ConditionalAnd
                    : TryConsume('=')
                        ? TokenType.AndAssign
                        : TokenType.And);
                break;
            case '^':
                CreateToken(loc, TryConsume('=')
                    ? TokenType.XorAssign
                    : TokenType.Xor);
                break;
            case '|':
                CreateToken(loc, TryConsume('|')
                    ? TokenType.ConditionalOr
                    : TryConsume('=')
                        ? TokenType.OrAssign
                        : TokenType.Or);
                break;
            case >= 'A' and <= 'Z'
                or >= 'a' and <= 'z'
                or '_':
                CreateAlphaNumericToken(loc, c);
                break;
            case '"' or '\'':
                CreateStringToken(loc, c);
                break;
            case >= '0' and <= '9':
                CreateDenaryNumberToken(loc, c);
                break;
            case '#':
                if (TryPeek(out char next)
                    && next == '*')
                {
                    Advance();
                    SkipMultiComment(loc);
                }
                else
                {
                    SkipSingleComment();
                }
                break;
            default:
                throw new ParserException(loc,
                    $"Read unrecognised symbol: '{c}'");
        }
    }

    private void CreateToken(
        SourceLocation loc,
        TokenType tokenType,
        Variant value = default)
    {
        _tokens.Add(new Token(loc, tokenType, value));
    }
    
    private void CreateAlphaNumericToken(
        SourceLocation loc,
        char c)
    {
        var sb = new StringBuilder();
        sb.Append(c);

        while (TryPeek(out char peek)
               && IsAlphaNumeric(peek))
        {
            Advance();
            sb.Append(peek);
        }

        string str = sb.ToString();

        // Is it a keyword? e.g. if, class
        if (GlobalMaps.KeywordMap.TryGetValue(str, out TokenType keywordType))
        {
            CreateToken(loc, keywordType);
            return;
        }

        // Is it a literal? e.g. true, false or nil
        if (GlobalMaps.LiteralMap.TryGetValue(str, out Variant literal))
        {
            CreateToken(loc, TokenType.Literal, literal);
            return;
        }
        
        CreateToken(loc, TokenType.Identifier, str);
    }

    private void CreateStringToken(
        SourceLocation loc,
        char delimiter)
    {
        var sb = new StringBuilder();

        while (TryPeek(out char peek)
               && peek != delimiter)
        {
            Advance();

            if (peek == '\\'
                && TryPeek(out char escapeCode)
                && StringExtensions.TryGetEscapeChar(escapeCode, out char escapeChar))
            {
                Advance();
                sb.Append(escapeChar);
            }
            else
            {
                sb.Append(peek);
            }
        }

        if (!Advance())
        {
            throw new ParserException(loc,
                $"String literal missing end delimiter: {delimiter}.");
        }
        
        string str = sb.ToString();

        CreateToken(loc, TokenType.Literal, str);
    }

    private void CreateDenaryNumberToken(
        SourceLocation loc,
        char c)
    {
        var sb = new StringBuilder();
        sb.Append(c);

        bool hasDecimal = false;

        while (TryPeek(out char peek)
               && IsInnerDigit(peek))
        {
            Advance();
            
            if (peek == '_')
            {
                continue;
            }
            
            sb.Append(peek);

            if (peek != '.')
            {
                continue;
            }

            if (hasDecimal)
            {
                throw new ParserException(loc,
                    "Number contained multiple decimal places.");
            }

            hasDecimal = true;
        }
        
        string str = sb.ToString();

        if (!double.TryParse(str, out double value))
        {
            throw new ParserException(loc,
                $"Failed to parse number '{str}'.");
        }
        
        CreateToken(loc, TokenType.Literal, value);
    }

    private void SkipSingleComment()
    {
        while (TryPeek(out char peek)
               && peek != '\n')
        {
            Advance();
        }
    }
    
    private void SkipMultiComment(SourceLocation loc)
    {
        char last = '\0';
        
        while (TryPeek(out char peek)
               && !(last == '*' && peek == '#'))
        {
            Advance();
            last = peek;
        }
        
        // Remove trailing '/'
        if (!Advance())
        {
            throw new ParserException(loc,
                "Multiline comment missing ending delimiter '*/'");
        }
    }
    
    private bool TryPeek(out char c)
    {
        int value = _reader.Peek();

        if (value < 0)
        {
            c = '\0';
            return false;
        }

        c = (char)value;
        return true;
    }

    private bool Advance()
    {
        int value = _reader.Read();

        if (value < 0)
        {
            return false;
        }
        
        char c = (char)value;

        switch (c)
        {
        case '\n':
            _column = 0;
            _line++;
            break;
        case '\r':
            _column = 0;
            break;
        default:
            _column++;
            break;
        }

        return true;
    }

    private bool TryConsume(char expected)
    {
        if (!TryPeek(out char c)
            || c != expected)
        {
            return false;
        }

        Advance();

        return true;
    }
}