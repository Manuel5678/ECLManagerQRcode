using System.Collections.Generic;

public interface IShortCodeGenerator
{
    List<string> GenerateCodes(int count);
}