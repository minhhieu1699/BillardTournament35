namespace Billiards.Domain;

public static class PhoneNormalizer
{
    public static string Normalize(string phone)
    {
        var digits = new string(phone.Where(char.IsDigit).ToArray());
        if (digits.StartsWith("84") && digits.Length >= 11)
            digits = "0" + digits[2..];
        return digits;
    }
}
