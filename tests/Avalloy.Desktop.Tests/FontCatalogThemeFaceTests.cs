using Avalloy.Preferences;
using Avalloy.Services;
using Avalloy.Typography;
using Avalonia;
using Avalonia.Controls;
using Avalonia.Media;
using AwesomeAssertions;
using Microsoft.VisualStudio.TestTools.UnitTesting;

namespace Avalloy.Desktop.Tests;

/// <summary>
/// A theme names a FACE, not just a family: when the font pref sits on "Theme default", the features and weights
/// written alongside the theme's family are those of the catalog face with that family. Before, a defer pick
/// wrote an empty feature set and default weights, so a theme could choose a family but never its stylistic sets.
/// <para>
/// The catalog-level tests pin the match and the write; the <see cref="ThemeService"/> ones pin that it happens
/// at the right moment in the real apply — after the theme (phase 3) and the baseline (phase 3b) have written the
/// family it reads, and fresh on every apply, so switching to a theme without the face turns its features off.
/// </para>
/// </summary>
[TestClass]
public sealed class FontCatalogThemeFaceTests
{
    // Distinct from Tokens.axaml's defaults (Normal / SemiBold) and from each other, so an assertion on them can
    // only pass when the expected face's values were the ones written.
    private static readonly FontFaceDef NameSans = FontFaceDef.Bundled("at-name-sans-text", "AT Name Sans Text",
        "avares://App/Assets/Fonts/ui/at-name-sans-text#AT Name Sans Text",
        features: "ss09", weights: [FontWeight.Medium], emphaticWeight: FontWeight.Medium);

    private static readonly FontFaceDef Inter = FontFaceDef.Bundled("inter", "Inter",
        "avares://App/Assets/Fonts/ui/inter#Inter",
        features: "cv11", weights: [FontWeight.Bold], emphaticWeight: FontWeight.Bold);

    private static readonly FontFaceDef NameCode = FontFaceDef.Bundled("at-name-code", "AT Name Code",
        "avares://App/Assets/Fonts/code/at-name-code#AT Name Code",
        features: "zero", weights: [FontWeight.Medium], plainWeight: FontWeight.Light,
        emphaticWeight: FontWeight.Medium);

    private static FontCatalog UiCatalog() => new(FontAxis.Ui, [FontFaceDef.ThemeDefault(), Inter, NameSans]);
    private static FontCatalog MonoCatalog() => new(FontAxis.Code, [FontFaceDef.ThemeDefault(), NameCode]);

    // ---- The match ----------------------------------------------------------------------------------------------

    [TestMethod]
    [DataRow("AT Name Sans Text", DisplayName = "bare name")]
    [DataRow("at name sans text", DisplayName = "case differs")]
    [DataRow("AT Name Sans Text, $Default", DisplayName = "fallback tail")]
    [DataRow("AT Name Sans Text, Helvetica Neue, sans-serif", DisplayName = "fallback stack")]
    [DataRow("avares://App/Assets/Fonts/ui/at-name-sans-text#AT Name Sans Text", DisplayName = "same source")]
    [DataRow("avares://Other/Assets/Fonts#AT Name Sans Text, $Default", DisplayName = "other source + tail")]
    [DataRow("fonts:App#AT Name Sans Text", DisplayName = "font collection")]
    [DataRow("\"AT Name Sans Text\", $Default", DisplayName = "quoted")]
    public void FaceForFamily_Matches_On_The_Primary_Family_Name(string family) =>
        UiCatalog().FaceForFamily(new FontFamily(family)).Should().BeSameAs(NameSans);

    /// <summary>The <c>compositefont:</c> case is the one a string comparison gets wrong, so prove the input really
    /// is one: a family with a fallback tail is keyed and stringified as a composite by Avalonia.</summary>
    [TestMethod]
    public void FaceForFamily_Sees_Through_A_Composite_Family()
    {
        var composite = new FontFamily("AT Name Sans Text, $Default");
        composite.ToString().Should().StartWith("compositefont:", "the test is only meaningful for a composite");

        UiCatalog().FaceForFamily(composite).Should().BeSameAs(NameSans);
    }

    [TestMethod]
    [DataRow("AT Name Sans Text Display", DisplayName = "longer name")]
    [DataRow("AT Name", DisplayName = "prefix")]
    [DataRow("Helvetica Neue, AT Name Sans Text", DisplayName = "face is only a fallback")]
    [DataRow("$Default", DisplayName = "default only")]
    public void FaceForFamily_Finds_Nothing_For_Another_Family(string family) =>
        UiCatalog().FaceForFamily(new FontFamily(family)).Should().BeNull();

    [TestMethod]
    public void FaceForFamily_Of_Null_Is_Null() => UiCatalog().FaceForFamily(null).Should().BeNull();

    /// <summary>Picker order decides between two entries for one family (a catalog may list the same family with
    /// different features).</summary>
    [TestMethod]
    public void FaceForFamily_Takes_The_First_Face_In_Picker_Order()
    {
        var plain = NameSans with { Id = "at-name-sans-plain", Features = null };
        new FontCatalog(FontAxis.Ui, [FontFaceDef.ThemeDefault(), plain, NameSans])
            .FaceForFamily(new FontFamily("AT Name Sans Text")).Should().BeSameAs(plain);
    }

    // ---- FontCatalog.Apply --------------------------------------------------------------------------------------

    [TestMethod]
    public void Defer_Pick_Writes_The_Features_And_Weights_Of_The_Face_The_Theme_Named()
    {
        var res = new ResourceDictionary();
        var themed = new FontFamily("AT Name Sans Text, $Default");
        res["Font.Ui"] = themed;

        UiCatalog().Apply(res, "");

        res["Font.Ui"].Should().BeSameAs(themed, "a defer pick leaves the theme's own family standing");
        Tags(res["Font.Ui.Features"]).Should().Equal("ss09");
        res["Font.Ui.Weight"].Should().Be(FontWeight.Medium);
        res["Font.Ui.WeightPlain"].Should().Be(FontWeight.Normal);
    }

    [TestMethod]
    public void Defer_Pick_Reads_A_Family_Written_As_A_String()
    {
        var res = new ResourceDictionary { ["Font.Ui"] = "AT Name Sans Text" };

        UiCatalog().Apply(res, "");

        Tags(res["Font.Ui.Features"]).Should().Equal("ss09");
    }

    [TestMethod]
    public void Defer_Pick_On_The_Mono_Axis_Writes_The_Mono_Face()
    {
        var res = new ResourceDictionary { ["Font.Mono"] = new FontFamily("AT Name Code, $Default") };

        MonoCatalog().Apply(res, "");

        Tags(res["Font.Mono.Features"]).Should().Equal("zero");
        res["Font.Mono.Weight"].Should().Be(FontWeight.Medium);
        res["Font.Mono.WeightPlain"].Should().Be(FontWeight.Light);
    }

    /// <summary>Today's behaviour, unchanged, for a family the catalog doesn't list.</summary>
    [TestMethod]
    public void Defer_Pick_With_A_Family_Outside_The_Catalog_Writes_No_Features_And_Default_Weights()
    {
        var res = new ResourceDictionary { ["Font.Ui"] = new FontFamily("Georgia, $Default") };

        UiCatalog().Apply(res, "");

        Tags(res["Font.Ui.Features"]).Should().BeEmpty();
        res["Font.Ui.Weight"].Should().Be(FontWeight.SemiBold);
        res["Font.Ui.WeightPlain"].Should().Be(FontWeight.Normal);
    }

    /// <summary>A merged dictionary's family (the library default stack) is not a face anyone chose, so only the
    /// dictionary's own entry is consulted.</summary>
    [TestMethod]
    public void Defer_Pick_Ignores_A_Family_That_Only_A_Merged_Dictionary_Holds()
    {
        var res = new ResourceDictionary();
        res.MergedDictionaries.Add(new ResourceDictionary { ["Font.Ui"] = new FontFamily("AT Name Sans Text") });

        UiCatalog().Apply(res, "");

        Tags(res["Font.Ui.Features"]).Should().BeEmpty();
    }

    [TestMethod]
    public void Explicit_Pick_Wins_Over_The_Theme_Family()
    {
        var res = new ResourceDictionary { ["Font.Ui"] = new FontFamily("AT Name Sans Text") };

        UiCatalog().Apply(res, "inter");

        ((FontFamily)res["Font.Ui"]!).Name.Should().Be("Inter");
        Tags(res["Font.Ui.Features"]).Should().Equal("cv11");
        res["Font.Ui.Weight"].Should().Be(FontWeight.Bold);
    }

    /// <summary>An app whose catalog has no "Theme default" entry, so an empty pref resolves to the first face and the
    /// theme's family is overwritten exactly as before.</summary>
    [TestMethod]
    public void Catalog_Without_A_Defer_Face_Is_Unchanged()
    {
        var res = new ResourceDictionary { ["Font.Ui"] = new FontFamily("Inter") };

        new FontCatalog(FontAxis.Ui, [NameSans, Inter]).Apply(res, "");

        ((FontFamily)res["Font.Ui"]!).Name.Should().Be("AT Name Sans Text");
        Tags(res["Font.Ui.Features"]).Should().Equal("ss09");
    }

    // ---- Through ThemeService.Apply -----------------------------------------------------------------------------

    private const string FacedTheme = "faced";
    private const string PlainTheme = "plain";

    private string? _presetsRoot;

    [TestCleanup]
    public void Cleanup()
    {
        if (_presetsRoot is not null && Directory.Exists(_presetsRoot))
            Directory.Delete(_presetsRoot, recursive: true);
    }

    [TestMethod]
    public void Theme_Naming_A_Face_Gets_Its_Features_And_Weights_On_Both_Axes()
    {
        var app = new Application();

        BuildService(app).Apply(Prefs(FacedTheme));

        ((FontFamily)app.Resources["Font.Ui"]!).Name.Should().Be("AT Name Sans Text");
        Tags(app.Resources["Font.Ui.Features"]).Should().Equal("ss09");
        app.Resources["Font.Ui.Weight"].Should().Be(FontWeight.Medium);
        Tags(app.Resources["Font.Mono.Features"]).Should().Equal("zero");
        app.Resources["Font.Mono.WeightPlain"].Should().Be(FontWeight.Light);
    }

    [TestMethod]
    public void Theme_Naming_No_Font_Behaves_As_Before()
    {
        var app = new Application();

        BuildService(app).Apply(Prefs(PlainTheme));

        app.Resources.ContainsKey("Font.Ui").Should().BeFalse("no theme font and no baseline");
        Tags(app.Resources["Font.Ui.Features"]).Should().BeEmpty();
        app.Resources["Font.Ui.Weight"].Should().Be(FontWeight.SemiBold);
        app.Resources["Font.Ui.WeightPlain"].Should().Be(FontWeight.Normal);
        Tags(app.Resources["Font.Mono.Features"]).Should().BeEmpty();
    }

    [TestMethod]
    public void Switching_To_A_Theme_Without_The_Face_Turns_Its_Features_Off()
    {
        var app = new Application();
        var service = BuildService(app);

        service.Apply(Prefs(FacedTheme));
        Tags(app.Resources["Font.Ui.Features"]).Should().Equal(["ss09"], "precondition: the faced theme applied");

        service.Apply(Prefs(PlainTheme));

        Tags(app.Resources["Font.Ui.Features"]).Should().BeEmpty();
        app.Resources["Font.Ui.Weight"].Should().Be(FontWeight.SemiBold);
        Tags(app.Resources["Font.Mono.Features"]).Should().BeEmpty();
        app.Resources["Font.Mono.WeightPlain"].Should().Be(FontWeight.Normal);
    }

    [TestMethod]
    public void Explicit_Font_Pick_Wins_Over_The_Theme()
    {
        var app = new Application();

        BuildService(app).Apply(Prefs(FacedTheme, uiFont: "inter"));

        ((FontFamily)app.Resources["Font.Ui"]!).Name.Should().Be("Inter");
        Tags(app.Resources["Font.Ui.Features"]).Should().Equal("cv11");
        app.Resources["Font.Ui.Weight"].Should().Be(FontWeight.Bold);
        Tags(app.Resources["Font.Mono.Features"]).Should().Equal(["zero"], "the mono pref still defers");
    }

    /// <summary>A per-token override of the family lands after the font prefs, so the defer pick must follow it:
    /// a family the catalog doesn't list gets no features, and one it does gets that face's.</summary>
    [TestMethod]
    public void Family_Override_Replaces_The_Theme_Faces_Features()
    {
        var app = new Application();
        var service = BuildService(app);

        service.Apply(Prefs(FacedTheme, overrides: new Dictionary<string, string> { ["Font.Ui"] = "\"Georgia\"" }));

        ((FontFamily)app.Resources["Font.Ui"]!).Name.Should().Be("Georgia", "precondition: the override applied");
        Tags(app.Resources["Font.Ui.Features"]).Should().BeEmpty();
        app.Resources["Font.Ui.Weight"].Should().Be(FontWeight.SemiBold);
        Tags(app.Resources["Font.Mono.Features"]).Should().Equal(["zero"], "the mono family was not overridden");

        service.Apply(Prefs(PlainTheme, overrides: new Dictionary<string, string> { ["Font.Ui"] = "\"Inter\"" }));

        Tags(app.Resources["Font.Ui.Features"]).Should().Equal("cv11");
        app.Resources["Font.Ui.Weight"].Should().Be(FontWeight.Bold);
    }

    /// <summary>Re-resolving the face after a family override must not undo the user's OTHER overrides: an app
    /// schema can expose the face's weight as a token, and an explicitly tweaked token always wins.</summary>
    [TestMethod]
    public void Family_Override_Keeps_An_Explicit_Weight_Override()
    {
        var app = new Application();
        var schema = AvalloyTokens.Schema.Compose(new TokenSchema(new Dictionary<string, TokenKind>
        {
            ["Font.Ui.Weight"] = TokenKind.FontWeight,
        }));

        BuildService(app, schema: schema).Apply(Prefs(FacedTheme, overrides: new Dictionary<string, string>
        {
            ["Font.Ui"] = "\"Inter\"",
            ["Font.Ui.Weight"] = "\"Light\"",
        }));

        Tags(app.Resources["Font.Ui.Features"]).Should().Equal(["cv11"], "precondition: the face was re-resolved");
        app.Resources["Font.Ui.Weight"].Should().Be(FontWeight.Light);
        app.Resources["Font.Ui.WeightPlain"].Should().Be(FontWeight.Normal, "not overridden: Inter's own");
    }

    /// <summary>The baseline is a face the app chose for themes that name none, so it gets its catalog entry's
    /// features too — the same face renders the same whether the user picked it or a theme fell back to it.</summary>
    [TestMethod]
    public void Theme_Naming_No_Font_Gets_The_Baseline_Faces_Features()
    {
        var app = new Application();

        BuildService(app, baselineBodyFont: NameSans.Family).Apply(Prefs(PlainTheme));

        Tags(app.Resources["Font.Ui.Features"]).Should().Equal("ss09");
    }

    private ThemeService BuildService(Application app, FontFamily? baselineBodyFont = null,
        TokenSchema? schema = null)
    {
        _presetsRoot = Path.Combine(Path.GetTempPath(), "avalloy-font-face-tests", Guid.NewGuid().ToString("n"));
        var themes = Path.Combine(_presetsRoot, "themes");
        Directory.CreateDirectory(themes);
        WriteTheme(themes, FacedTheme, """
            "Font.Ui": "AT Name Sans Text, $Default", "Font.Mono": "AT Name Code, $Default"
            """);
        WriteTheme(themes, PlainTheme, "");

        return new ThemeService(
            app: app,
            themes: PresetCatalog.Load(userPresetsRoot: _presetsRoot),
            schema: schema ?? AvalloyTokens.Schema,
            defaultLightName: PlainTheme,
            defaultDarkName: PlainTheme,
            monoFonts: MonoCatalog(),
            uiFonts: UiCatalog(),
            baselineBodyFont: baselineBodyFont);
    }

    private static void WriteTheme(string dir, string name, string tokens) =>
        File.WriteAllText(Path.Combine(dir, $"{name}.json"), $$"""
            {
              "name": "{{name}}",
              "displayName": "{{name}}",
              "kind": "theme",
              "variant": "light",
              "tokens": { {{tokens}} }
            }
            """);

    private static IEnumerable<string> Tags(object? features) =>
        ((FontFeatureCollection)features!).Select(f => f.Tag);

    private static IAppearanceModel Prefs(string theme, string uiFont = "", string monoFont = "",
        IReadOnlyDictionary<string, string>? overrides = null) =>
        new FakeAppearance
        {
            ThemePresetLight = theme, UiFont = uiFont, MonoFont = monoFont,
            ThemeOverridesLight = overrides ?? new Dictionary<string, string>(),
        };

    /// <summary>Variant pinned to Light so the resolver never consults the OS — there is no platform here.</summary>
    private sealed class FakeAppearance : IAppearanceModel
    {
        public string DensityPreset => "";
        public string ThemePresetLight { get; init; } = "";
        public string ThemePresetDark => "";
        public ThemeVariantPreference ThemeVariant => ThemeVariantPreference.Light;
        public string IconPackId => "";
        public string MonoFont { get; init; } = "";
        public string UiFont { get; init; } = "";
        public bool AutoSwitchVariant => false;
        public bool UseSystemAccent => false;
        public bool UseSystemFocusColor => false;
        public IReadOnlyDictionary<string, string> ThemeOverridesLight { get; init; } = new Dictionary<string, string>();
        public IReadOnlyDictionary<string, string> ThemeOverridesDark { get; } = new Dictionary<string, string>();
    }
}
