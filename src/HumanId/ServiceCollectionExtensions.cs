using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.DependencyInjection.Extensions;

namespace HumanId;

/// <summary>
/// Extension methods for registering <see cref="IdCodeEncoder"/> instances with <see cref="IServiceCollection"/>.
/// </summary>
public static class ServiceCollectionExtensions
{
    /// <summary>
    /// Registers a default singleton <see cref="IdCodeEncoder"/>.
    /// </summary>
    /// <param name="services">The dependency injection service collection.</param>
    /// <param name="seed">The deterministic seed.</param>
    /// <param name="prefix">Optional prefix prepended to generated codes.</param>
    /// <param name="separator">Separator between prefix and code body (defaults to <c>"-"</c>).</param>
    /// <param name="checkLetter">Whether codes end with a check letter (defaults to <see langword="true"/>).</param>
    public static IServiceCollection AddIdCodeEncoder(
        this IServiceCollection services,
        string seed,
        string? prefix = null,
        string separator = "-",
        bool checkLetter = true)
    {
        ArgumentNullException.ThrowIfNull(services);
        var encoder = new IdCodeEncoder(seed, prefix, separator, checkLetter);
        services.TryAddSingleton(encoder);
        return services;
    }

    /// <summary>
    /// Registers a named singleton <see cref="IdCodeEncoder"/> both as a keyed service
    /// (<see cref="ServiceProviderKeyedServiceExtensions.GetRequiredKeyedService{T}(IServiceProvider, object?)"/>)
    /// and in <see cref="IIdCodeEncoderFactory"/>.
    /// </summary>
    /// <param name="services">The dependency injection service collection.</param>
    /// <param name="name">The domain key (for example, <c>"Users"</c> or <c>"Orders"</c>).</param>
    /// <param name="seed">The deterministic seed for this domain.</param>
    /// <param name="prefix">Optional prefix prepended to generated codes.</param>
    /// <param name="separator">Separator between prefix and code body (defaults to <c>"-"</c>).</param>
    /// <param name="checkLetter">Whether codes end with a check letter (defaults to <see langword="true"/>).</param>
    public static IServiceCollection AddKeyedIdCodeEncoder(
        this IServiceCollection services,
        string name,
        string seed,
        string? prefix = null,
        string separator = "-",
        bool checkLetter = true)
    {
        ArgumentNullException.ThrowIfNull(services);
        ArgumentException.ThrowIfNullOrEmpty(name);

        var encoder = new IdCodeEncoder(seed, prefix, separator, checkLetter);
        services.AddKeyedSingleton(name, encoder);
        services.AddSingleton(new NamedEncoderRegistration(name, encoder));
        services.TryAddSingleton<IIdCodeEncoderFactory, DefaultIdCodeEncoderFactory>();

        return services;
    }

    /// <summary>
    /// Registers a named singleton <see cref="IdCodeEncoder"/> using a configuration delegate.
    /// </summary>
    public static IServiceCollection AddKeyedIdCodeEncoder(
        this IServiceCollection services,
        string name,
        Action<IdCodeEncoderOptions> configure)
    {
        ArgumentNullException.ThrowIfNull(services);
        ArgumentNullException.ThrowIfNull(configure);

        var options = new IdCodeEncoderOptions();
        configure(options);

        return services.AddKeyedIdCodeEncoder(name, options.Seed, options.Prefix, options.Separator, options.CheckLetter);
    }

    private sealed record NamedEncoderRegistration(string Name, IdCodeEncoder Encoder);

    private sealed class DefaultIdCodeEncoderFactory : IIdCodeEncoderFactory
    {
        private readonly Dictionary<string, IdCodeEncoder> _encoders;

        public DefaultIdCodeEncoderFactory(IEnumerable<NamedEncoderRegistration> registrations)
        {
            _encoders = new Dictionary<string, IdCodeEncoder>(StringComparer.Ordinal);
            foreach (var reg in registrations)
            {
                _encoders[reg.Name] = reg.Encoder;
            }
        }

        public IdCodeEncoder GetEncoder(string name)
        {
            ArgumentException.ThrowIfNullOrEmpty(name);
            if (_encoders.TryGetValue(name, out var encoder))
            {
                return encoder;
            }
            throw new KeyNotFoundException($"No IdCodeEncoder registered with name '{name}'.");
        }

        public bool TryGetEncoder(string name, out IdCodeEncoder? encoder)
        {
            if (string.IsNullOrEmpty(name))
            {
                encoder = null;
                return false;
            }
            return _encoders.TryGetValue(name, out encoder);
        }
    }
}
