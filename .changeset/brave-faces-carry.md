---
type: feat
"Avalloy.Desktop"
---

A theme can now put an app on a whole font face, OpenType features and weights included, not just its family. When the font preference is on "Theme default", `FontCatalog.Apply` looks up the catalog face whose family matches the one the theme (or the app's baseline font) set in `Font.Ui` / `Font.Mono`, and writes that face's features and plain and emphatic weights. Before, it wrote no features and the default weights, so a theme naming "AT Name Sans Text" got the family without its `ss09`. The match uses the primary family name, so `"AT Name Sans Text, $Default"` and a bundled `avares://…#AT Name Sans Text` both find the face. To use it, list the faces your themes name in the app's font catalog. A family with no catalog face, an explicit font pick, and catalogs without a "Theme default" entry behave as before. Switching to a theme that names another face still turns the first face's features off. New: `FontCatalog.FaceForFamily(FontFamily)`.
