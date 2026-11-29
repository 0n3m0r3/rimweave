namespace RimWeave.Willingness;

/// <summary>The withdrawal state reported by the extension independently of stance.</summary>
public enum WithdrawalState
{
    /// <summary>No withdrawal is reported.</summary>
    None,
    /// <summary>A withdrawal or stop has been requested.</summary>
    Requested,
    /// <summary>The extension reports that withdrawal or stop has been carried out.</summary>
    Executed
}
