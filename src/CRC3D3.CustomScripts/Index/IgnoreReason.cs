namespace CRC3D3.CustomScripts.Index;

/// <summary>Reason why file in root is not served.</summary>
internal enum IgnoreReason
{
    /// <summary>File directly in root, outside any mod folder.</summary>
    NotInModFolder,

    /// <summary>File without script extension.</summary>
    NotScript,

    /// <summary>Script over <see cref="ModScan.MaxBytes"/>; blocks its key.</summary>
    TooLarge,

    /// <summary>Script of 0 bytes; blocks its key.</summary>
    Empty,

    /// <summary>Name with character that Windows refuses.</summary>
    BadName,
}
