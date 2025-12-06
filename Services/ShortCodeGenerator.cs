using EclQrCodeManagerAPI.Data;

public class ShortCodeGenerator : IShortCodeGenerator
{
    private const string StartCode = "1111aa1a";
    private const int MaxDecimal = 9999;
    private const string HexChars = "0123456789abcdefghijklmnopqrstuvwxyz";

    private readonly AppDbContext _db;
    private string _lastGeneratedCode;

    public ShortCodeGenerator(AppDbContext db)
    {
        _db = db;

        // Load the last generated code from the database
        var sequence = _db.Sequences.FirstOrDefault(s => s.Id == "ShortCodeSequence");
        _lastGeneratedCode = sequence?.LastGeneratedCode ?? StartCode;
    }

    public List<string> GenerateCodes(int count)
    {
        var codes = new List<string>(count);
        var currentCode = _lastGeneratedCode;

        for (int i = 0; i < count; i++)
        {
            codes.Add($"https://ecl.inc/{currentCode}");
            currentCode = IncrementCode(currentCode);
        }

        _lastGeneratedCode = currentCode;

        // Save the last generated code to the database
        var sequence = _db.Sequences.FirstOrDefault(s => s.Id == "ShortCodeSequence");
        if (sequence == null)
        {
            sequence = new Sequence { Id = "ShortCodeSequence", LastGeneratedCode = _lastGeneratedCode };
            _db.Sequences.Add(sequence);
        }
        else
        {
            sequence.LastGeneratedCode = _lastGeneratedCode;
            _db.Sequences.Update(sequence);
        }
        _db.SaveChanges();

        return codes;
    }

    private string IncrementCode(string code)
    {
        if (code.Length != 8)
            throw new ArgumentException("Code must be exactly 8 characters long.");

        // Split into decimal prefix and alphanumeric suffix
        var decimalPart = int.Parse(code.Substring(0, 4));
        var suffix = code.Substring(4);

        // Convert suffix into base-36 integer
        int value = 0;
        foreach (char c in suffix)
        {
            value *= 36;
            if (char.IsDigit(c))
                value += c - '0';
            else
                value += 10 + (c - 'a');
        }

        // Increment
        value++;

        // Handle rollover
        if (value >= Math.Pow(36, suffix.Length))
        {
            value = 0;
            decimalPart++;
        }

        if (decimalPart > MaxDecimal)
            throw new InvalidOperationException("Code generation limit exceeded.");

        // Convert back to base-36 string
        var newSuffix = "";
        int temp = value;
        for (int i = 0; i < suffix.Length; i++)
        {
            int digit = temp % 36;
            temp /= 36;
            newSuffix = (digit < 10 ? (char)('0' + digit) : (char)('a' + digit - 10)) + newSuffix;
        }

        return $"{decimalPart:D4}{newSuffix}";
    }


    //private string IncrementCode(string code)
    //{
    //    // Validate the input code length
    //    if (code.Length != 8)
    //        throw new ArgumentException("Code must be exactly 8 characters long.");

    //    var decimalPart = int.Parse(code.Substring(0, 4));
    //    var hexPart = code.Substring(4);

    //    // Increment the hexadecimal part
    //    var hexValue = Convert.ToInt32(hexPart, 36) + 1;
    //    if (hexValue >= Math.Pow(36, 4)) // Roll over the hex part
    //    {
    //        hexValue = 0;
    //        decimalPart++;
    //    }

    //    if (decimalPart > MaxDecimal)
    //        throw new InvalidOperationException("Code generation limit exceeded.");

    //    var newHexPart = Convert.ToString(hexValue, 36).PadLeft(4, '0');
    //    return $"{decimalPart:D4}{newHexPart}";
    //}
}