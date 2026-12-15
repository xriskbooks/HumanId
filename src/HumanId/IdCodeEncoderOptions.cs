namespace HumanId;

/// <summary>
/// Configuration options for registering a seeded <see cref="IdCodeEncoder"/> in dependency injection.
/// </summary>
public sealed class IdCodeEncoderOptions
{
    /// <summary>
    /// Gets or sets the unique seed used to derive scrambling constants (for example, <c>"Users-v1"</c>).
    /// </summary>
    public string Seed { get; set; } = string.Empty;

    /// <summary>
    /// Gets or sets an optional prefix prepended to generated codes (for example, <c>"USR"</c>).
    /// </summary>
    public string? Prefix { get; set; }

    /// <summary>
    /// Gets or sets the separator placed between <see cref="Prefix"/> and the encoded body (defaults to <c>"-"</c>).
    /// </summary>
    public string Separator { get; set; } = "-";

    /// <summary>
    /// Gets or sets whether codes end with a check letter that lets decoding reject a single wrong letter
    /// or two swapped neighbouring letters (defaults to <see langword="true"/>).
    /// </summary>
    public bool CheckLetter { get; set; } = true;
}
