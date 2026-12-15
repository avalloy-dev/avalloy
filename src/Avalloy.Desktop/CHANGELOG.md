# Avalloy.Desktop

## 1.1.0

### 🚀 Enhancements

- A theme can now put an app on a whole font face, OpenType features and weights included, not just its family. When the font preference is on "Theme default", `FontCatalog.Apply` looks up the catalog face whose family matches the one the theme (or the app's baseline font) set in `Font.Ui` / `Font.Mono`, and writes that face's features and plain and emphatic weights. Before, it wrote no features and the default weights, so a theme naming "AT Name Sans Text" got the family without its `ss09`. The match uses the primary family name, so `"AT Name Sans Text, $Default"` and a bundled `avares://…#AT Name Sans Text` both find the face. To use it, list the faces your themes name in the app's font catalog. A family with no catalog face, an explicit font pick, and catalogs without a "Theme default" entry behave as before. Switching to a theme that names another face still turns the first face's features off. New: `FontCatalog.FaceForFamily(FontFamily)`.

### 🩹 Fixes

- Monospace text now uses the mono face's OpenType features instead of the UI face's. An app that sets `TextElement.FontFeatures` to `Font.Ui.Features` on its Window and PopupRoot had those features inherited by every Avalloy surface that switches to `Font.Mono` (the `mono` and `code` text classes, log viewer rows, shortcut chips, field prefixes, suffixes and counters, number fields, `AlloySelect` mono rows, the font size stepper, mono text areas), and a tag such as `ss09` means something different in each family. Each of those places now sets `FontFeatures` to `{DynamicResource Font.Mono.Features}` next to its family. An app that renders its own text in `Font.Mono` under an inherited UI feature list should do the same.
- Toasts with buttons now close when you press one of them, after running its action, even if the action fails. Before, a button ran its action but left the toast on screen, so a toast that stays until answered never went away and its buttons seemed to do nothing.

### 🌊 Dependencies

- Avalloy.Base@1.1.0
- Avalloy.Common@1.1.0

## 1.0.0

### Major Changes

- Initial release
