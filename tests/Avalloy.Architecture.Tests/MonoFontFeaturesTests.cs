using System.Text.RegularExpressions;
using System.Xml.Linq;
using AwesomeAssertions;
using Microsoft.VisualStudio.TestTools.UnitTesting;

namespace Avalloy.Architecture.Tests;

/// <summary>
/// An app sets <c>TextElement.FontFeatures</c> to <c>Font.Ui.Features</c> on its Window and PopupRoot so UI text
/// gets its face's OpenType features, and <c>FontFeatures</c> inherits. A descendant that switches its family to
/// <c>Font.Mono</c> but leaves <c>FontFeatures</c> alone inherits the UI face's list, and a feature tag means
/// whatever each face's designer assigned it: one family's <c>ss09</c> is a single-storey a, another's is a
/// different i. So every place that puts text on <c>Font.Mono</c> also sets <c>Font.Mono.Features</c>, on the same
/// element or in the same style, and this test fails on one that doesn't.
/// </summary>
[TestClass]
public class MonoFontFeaturesTests
{
    /// <summary>Family keys whose features must travel with them; the partner key is the family key plus
    /// <c>.Features</c> (<c>FontCatalog.FeaturesKey</c>).</summary>
    private static readonly string[] FamilyKeys = ["Font.Mono"];

    [TestMethod]
    public void Every_Shipped_Font_Mono_Family_Sets_Font_Mono_Features_Beside_It()
    {
        var src = Path.Combine(RepoRoot(), "src");
        var files = Directory.EnumerateFiles(src, "*.axaml", SearchOption.AllDirectories)
            .Where(f => !f.Contains($"{Path.DirectorySeparatorChar}obj{Path.DirectorySeparatorChar}")
                        && !f.Contains($"{Path.DirectorySeparatorChar}bin{Path.DirectorySeparatorChar}"))
            .ToList();

        var sites = 0;
        var unpaired = new List<string>();
        foreach (var file in files)
        {
            var result = Check(File.ReadAllText(file));
            sites += result.Sites;
            unpaired.AddRange(result.Unpaired.Select(u => $"{Path.GetRelativePath(RepoRoot(), file)}: {u}"));
        }

        // Not vacuous: the shipped styles put a couple of dozen surfaces on the mono face.
        sites.Should().BeGreaterThan(15, "the guard is only evidence if it found the shipped mono surfaces");
        unpaired.Should().BeEmpty(
            "a Font.Mono family without Font.Mono.Features inherits the UI face's OpenType features");
    }

    [TestMethod]
    public void A_Mono_Attribute_Without_Its_Features_Is_Caught()
    {
        var result = Check("""
            <StackPanel xmlns="https://github.com/avaloniaui">
                <TextBlock FontFamily="{DynamicResource Font.Mono}" Text="unpaired"/>
                <TextBlock FontFamily="{DynamicResource Font.Mono}" FontFeatures="{DynamicResource Font.Mono.Features}"/>
                <TextBlock FontFamily="{DynamicResource Font.Mono}" FontFeatures="{DynamicResource Font.Ui.Features}"/>
                <TextBlock FontFamily="{DynamicResource Font.Ui}"/>
            </StackPanel>
            """);

        result.Sites.Should().Be(3);
        result.Unpaired.Should().HaveCount(2, "the bare one and the one carrying the wrong face's features");
    }

    [TestMethod]
    public void A_Mono_Setter_Without_Its_Features_Setter_Is_Caught()
    {
        var result = Check("""
            <Styles xmlns="https://github.com/avaloniaui">
                <Style Selector="TextBlock.bare">
                    <Setter Property="FontFamily" Value="{DynamicResource Font.Mono}"/>
                </Style>
                <Style Selector="TextBlock.paired">
                    <Setter Property="FontFamily" Value="{DynamicResource Font.Mono}"/>
                    <Setter Property="FontFeatures" Value="{DynamicResource Font.Mono.Features}"/>
                </Style>
                <Style Selector="Border.host">
                    <Setter Property="TextElement.FontFamily" Value="{StaticResource Font.Mono}"/>
                    <Setter Property="TextElement.FontFeatures" Value="{StaticResource Font.Mono.Features}"/>
                </Style>
                <Style Selector="Border.attached-mismatch">
                    <Setter Property="TextElement.FontFamily" Value="{DynamicResource Font.Mono}"/>
                    <Setter Property="FontFeatures" Value="{DynamicResource Font.Mono.Features}"/>
                </Style>
            </Styles>
            """);

        result.Sites.Should().Be(4);
        result.Unpaired.Should().HaveCount(2, "the bare style and the one pairing an attached family with a plain features setter");
    }

    private sealed record Result(int Sites, List<string> Unpaired);

    private static Result Check(string xaml)
    {
        var doc = XDocument.Parse(xaml, LoadOptions.SetLineInfo);
        var sites = 0;
        var unpaired = new List<string>();

        foreach (var element in doc.Descendants())
        {
            // Attribute form: FontFamily="{DynamicResource Font.Mono}" (or TextElement.FontFamily=…).
            foreach (var attribute in element.Attributes())
            {
                var name = attribute.Name.LocalName;
                if (!name.EndsWith("FontFamily", StringComparison.Ordinal)) continue;
                if (FamilyKey(attribute.Value) is not { } key) continue;

                sites++;
                var partner = element.Attribute(FeaturesName(name))?.Value;
                if (partner is null || ResourceKey(partner) != key + ".Features")
                    unpaired.Add($"line {Line(element)}: <{element.Name.LocalName} {name}=\"{attribute.Value}\"> without {FeaturesName(name)}=\"{{DynamicResource {key}.Features}}\"");
            }

            // Setter form: <Setter Property="FontFamily" Value="{DynamicResource Font.Mono}"/>, partnered by a
            // sibling setter in the same style.
            if (element.Name.LocalName != "Setter") continue;
            var property = element.Attribute("Property")?.Value;
            if (property is null || !property.EndsWith("FontFamily", StringComparison.Ordinal)) continue;
            if (element.Attribute("Value")?.Value is not { } value || FamilyKey(value) is not { } setterKey) continue;

            sites++;
            var featuresProperty = FeaturesName(property);
            var paired = element.Parent!.Elements()
                .Where(e => e.Name.LocalName == "Setter" && e.Attribute("Property")?.Value == featuresProperty)
                .Any(e => e.Attribute("Value")?.Value is { } v && ResourceKey(v) == setterKey + ".Features");
            if (!paired)
                unpaired.Add($"line {Line(element)}: Setter {property} = {value} without a {featuresProperty} setter for {setterKey}.Features");
        }

        return new Result(sites, unpaired);
    }

    private static readonly Regex ResourceReference =
        new(@"^\{\s*(?:DynamicResource|StaticResource)\s+(?:ResourceKey\s*=\s*)?(?<key>[^\s,}]+)\s*\}$");

    private static string? ResourceKey(string value)
    {
        var match = ResourceReference.Match(value.Trim());
        return match.Success ? match.Groups["key"].Value : null;
    }

    private static string? FamilyKey(string value) => ResourceKey(value) is { } key && FamilyKeys.Contains(key) ? key : null;

    /// <summary><c>FontFamily</c> → <c>FontFeatures</c>, keeping an owner prefix (<c>TextElement.</c>).</summary>
    private static string FeaturesName(string familyName) => familyName[..^"FontFamily".Length] + "FontFeatures";

    private static int Line(XElement element) => ((System.Xml.IXmlLineInfo)element).LineNumber;

    private static string RepoRoot()
    {
        for (var dir = new DirectoryInfo(AppContext.BaseDirectory); dir is not null; dir = dir.Parent)
        {
            if (File.Exists(Path.Combine(dir.FullName, "Avalloy.slnx"))) return dir.FullName;
        }

        throw new InvalidOperationException("Avalloy.slnx not found above " + AppContext.BaseDirectory);
    }
}
