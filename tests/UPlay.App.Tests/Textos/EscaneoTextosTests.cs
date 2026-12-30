using System.Globalization;
using System.Text;
using System.Xml.Linq;
using UPlay.Application.Textos;
using Xunit;

namespace UPlay.App.Tests.Textos;

public sealed class EscaneoTextosTests
{
    private static readonly string[] VisibleXamlAttributes =
    [
        "Text",
        "Content",
        "Header",
        "PlaceholderText",
        "Title",
        "Message",
        "Description",
        "PrimaryButtonText",
        "SecondaryButtonText",
        "CloseButtonText",
        "Label",
        "PaneTitle"
    ];

    // Technical strings that are never shown as UI text: executable names, Win32 library and
    // entry point names, and the Windows App SDK instance key.
    private static readonly string[] TechnicalLiterals =
    [
        "explorer.exe",
        "user32.dll",
        "kernel32.dll",
        "ole32.dll",
        "MessageBoxW",
        "CreateEventW",
        "UPlay.GameHub.Main",
        @"Local\UPlay.GameHub.Activate."
    ];

    [Fact]
    public void Xaml_NoTieneLiteralesVisiblesFueraDeUiText()
    {
        var uiTextValues = UiText.All.Select(entry => entry.Value).ToHashSet(StringComparer.Ordinal);
        var violations = new List<string>();

        foreach (var file in EnumerateSourceFiles(Path.Combine("src", "UPlay.App"), "*.xaml"))
        {
            var document = XDocument.Load(file);
            foreach (var element in document.Descendants())
            {
                foreach (var attribute in element.Attributes())
                {
                    if (!VisibleXamlAttributes.Contains(attribute.Name.LocalName, StringComparer.Ordinal))
                    {
                        continue;
                    }

                    var value = attribute.Value.Trim();
                    if (value.Length == 0 || value.StartsWith('{'))
                    {
                        continue;
                    }

                    if (!uiTextValues.Contains(value))
                    {
                        violations.Add($"{Relative(file)}: {element.Name.LocalName}.{attribute.Name.LocalName} = \"{value}\"");
                    }
                }

                foreach (var text in element.Nodes().OfType<XText>())
                {
                    var value = text.Value.Trim();
                    if (value.Length > 0 && !uiTextValues.Contains(value))
                    {
                        violations.Add($"{Relative(file)}: texto literal \"{value}\"");
                    }
                }
            }
        }

        Assert.Empty(violations);
    }

    [Fact]
    public void CodigoDeInterfaz_NoTieneLiteralesVisiblesFueraDeUiText()
    {
        var uiTextValues = UiText.All.Select(entry => entry.Value).ToHashSet(StringComparer.Ordinal);
        var violations = new List<string>();

        foreach (var file in EnumerateSourceFiles(Path.Combine("src", "UPlay.App"), "*.cs"))
        {
            var source = File.ReadAllText(file);
            foreach (var literal in ExtractStringLiterals(source))
            {
                if (IsAllowedLiteral(literal.Value, uiTextValues))
                {
                    continue;
                }

                violations.Add($"{Relative(file)}:{literal.Line}: \"{literal.Value}\"");
            }
        }

        Assert.Empty(violations);
    }

    private static bool IsAllowedLiteral(string value, HashSet<string> uiTextValues)
    {
        if (string.IsNullOrWhiteSpace(value) || uiTextValues.Contains(value))
        {
            return true;
        }

        if (TechnicalLiterals.Contains(value, StringComparer.Ordinal))
        {
            return true;
        }

        // Icon glyphs from Segoe Fluent Icons / Segoe MDL2 Assets are not user-visible text.
        return value.Length == 1 && value[0] is >= '\uE000' and <= '\uF8FF';
    }

    private static IEnumerable<string> EnumerateSourceFiles(string relativeDirectory, string pattern)
    {
        var directory = Path.Combine(RepositoryRoot(), relativeDirectory);
        return Directory
            .EnumerateFiles(directory, pattern, SearchOption.AllDirectories)
            .Where(file => !IsBuildOutput(relativeDirectory, file))
            .OrderBy(file => file, StringComparer.Ordinal);
    }

    private static bool IsBuildOutput(string relativeDirectory, string file)
    {
        var relative = Path.GetRelativePath(Path.Combine(RepositoryRoot(), relativeDirectory), file)
            .Replace('\\', '/');
        var parts = relative.Split('/');
        return parts.Any(part => part is "bin" or "obj")
            || relative.EndsWith(".g.cs", StringComparison.OrdinalIgnoreCase)
            || relative.EndsWith(".g.i.cs", StringComparison.OrdinalIgnoreCase);
    }

    private static string Relative(string file) =>
        Path.GetRelativePath(RepositoryRoot(), file).Replace('\\', '/');

    private static string RepositoryRoot()
    {
        var directory = new DirectoryInfo(AppContext.BaseDirectory);
        while (directory is not null)
        {
            if (File.Exists(Path.Combine(directory.FullName, "UPlay.sln")))
            {
                return directory.FullName;
            }

            directory = directory.Parent;
        }

        throw new InvalidOperationException("Repository root containing UPlay.sln was not found.");
    }

    private static List<(string Value, int Line)> ExtractStringLiterals(string source)
    {
        var results = new List<(string Value, int Line)>();
        var line = 1;

        for (var i = 0; i < source.Length; i++)
        {
            var current = source[i];

            if (current == '\n')
            {
                line++;
                continue;
            }

            if (current == '/' && i + 1 < source.Length && source[i + 1] == '/')
            {
                while (i < source.Length && source[i] != '\n')
                {
                    i++;
                }

                if (i < source.Length && source[i] == '\n')
                {
                    line++;
                }

                continue;
            }

            if (current == '/' && i + 1 < source.Length && source[i + 1] == '*')
            {
                i += 2;
                while (i + 1 < source.Length && !(source[i] == '*' && source[i + 1] == '/'))
                {
                    if (source[i] == '\n')
                    {
                        line++;
                    }

                    i++;
                }

                i++;
                continue;
            }

            if (current == '\'')
            {
                i++;
                while (i < source.Length && source[i] != '\'')
                {
                    if (source[i] == '\\')
                    {
                        i++;
                    }

                    i++;
                }

                continue;
            }

            var verbatim = false;
            var interpolatedPrefix = false;

            if (current == '@' && i + 1 < source.Length && source[i + 1] == '"')
            {
                verbatim = true;
                i++;
            }
            else if (current == '$' && i + 1 < source.Length && (source[i + 1] == '"' || source[i + 1] == '@'))
            {
                interpolatedPrefix = true;
                i++;
                if (source[i] == '@' && i + 1 < source.Length && source[i + 1] == '"')
                {
                    verbatim = true;
                    i++;
                }
            }
            else if (current == '@' && i + 2 < source.Length && source[i + 1] == '$' && source[i + 2] == '"')
            {
                verbatim = true;
                interpolatedPrefix = true;
                i += 2;
            }
            else if (current != '"')
            {
                continue;
            }

            _ = interpolatedPrefix;

            if (i + 2 < source.Length && source[i] == '"' && source[i + 1] == '"' && source[i + 2] == '"')
            {
                i += 3;
                var startLine = line;
                var builder = new StringBuilder();
                while (i + 2 < source.Length && !(source[i] == '"' && source[i + 1] == '"' && source[i + 2] == '"'))
                {
                    if (source[i] == '\n')
                    {
                        line++;
                    }

                    builder.Append(source[i]);
                    i++;
                }

                i += 2;
                results.Add((builder.ToString(), startLine));
                continue;
            }

            if (!verbatim)
            {
                i++;
            }
            else
            {
                i += 2;
            }

            var contentStartLine = line;
            var content = new StringBuilder();
            while (i < source.Length)
            {
                var ch = source[i];
                if (verbatim)
                {
                    if (ch == '"')
                    {
                        if (i + 1 < source.Length && source[i + 1] == '"')
                        {
                            content.Append('"');
                            i += 2;
                            continue;
                        }

                        break;
                    }
                }
                else
                {
                    if (ch == '\\' && i + 1 < source.Length)
                    {
                        var escaped = source[i + 1];
                        if (escaped == 'u'
                            && i + 5 < source.Length
                            && ushort.TryParse(
                                source.AsSpan(i + 2, 4),
                                NumberStyles.HexNumber,
                                CultureInfo.InvariantCulture,
                                out var codeUnit))
                        {
                            content.Append((char)codeUnit);
                            i += 6;
                            continue;
                        }

                        content.Append(escaped switch
                        {
                            'n' => '\n',
                            'r' => '\r',
                            't' => '\t',
                            '0' => '\0',
                            _ => escaped
                        });
                        i += 2;
                        continue;
                    }

                    if (ch == '"')
                    {
                        break;
                    }
                }

                if (ch == '\n')
                {
                    line++;
                }

                content.Append(ch);
                i++;
            }

            results.Add((content.ToString(), contentStartLine));
        }

        return results;
    }
}
