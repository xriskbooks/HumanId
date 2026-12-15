namespace HumanId;

/// <summary>
/// Resolves named <see cref="IdCodeEncoder"/> instances configured via dependency injection.
/// </summary>
public interface IIdCodeEncoderFactory
{
    /// <summary>
    /// Gets the <see cref="IdCodeEncoder"/> registered under the specified domain <paramref name="name"/>.
    /// </summary>
    /// <param name="name">The logical encoder name (for example, <c>"Users"</c> or <c>"Orders"</c>).</param>
    /// <returns>The configured <see cref="IdCodeEncoder"/> singleton.</returns>
    /// <exception cref="KeyNotFoundException">Thrown when no encoder is registered for <paramref name="name"/>.</exception>
    IdCodeEncoder GetEncoder(string name);

    /// <summary>
    /// Attempts to retrieve the <see cref="IdCodeEncoder"/> registered under <paramref name="name"/>.
    /// </summary>
    bool TryGetEncoder(string name, out IdCodeEncoder? encoder);
}
