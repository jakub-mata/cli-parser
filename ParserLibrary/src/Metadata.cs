namespace ParserLibrary;

/// <summary>
/// Metadata describing a given argument. As the parser functionally
/// explores the search space on-the-fly, it does not know about all
/// possible arguments. It is therefore necessary to have this
/// record prepared beforehand.
/// </summary>
/// <param name="Name">The name of the argument</param>
/// <param name="Aliases">Aliases of the argument</param>
/// <param name="Description">A short description.</param>
/// <param name="Type">The type it must have.</param>
/// <param name="IsRequired">Whether it is required.</param>
/// <param name="DefaultValue">If any, the default value.</param>
public record ArgumentMetadata(
    string Name,
    string[] Aliases,
    string Description,
    string Type,
    bool IsRequired,
    string? DefaultValue = null
);
