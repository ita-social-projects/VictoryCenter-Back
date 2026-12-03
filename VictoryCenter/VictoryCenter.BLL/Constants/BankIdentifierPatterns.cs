namespace VictoryCenter.BLL.Constants;

public static class BankIdentifierPatterns
{
    public static readonly string Digits = @"\A[0-9]+\z";
    public static readonly string UkrainianIban = @"\AUA[0-9]+\z";
    public static readonly string Swift = @"\A[a-zA-Z0-9]+\z";
}
