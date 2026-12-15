---
type: fix
"Avalloy.Desktop"
---

Monospace text now uses the mono face's OpenType features instead of the UI face's. An app that sets `TextElement.FontFeatures` to `Font.Ui.Features` on its Window and PopupRoot had those features inherited by every Avalloy surface that switches to `Font.Mono` (the `mono` and `code` text classes, log viewer rows, shortcut chips, field prefixes, suffixes and counters, number fields, `AlloySelect` mono rows, the font size stepper, mono text areas), and a tag such as `ss09` means something different in each family. Each of those places now sets `FontFeatures` to `{DynamicResource Font.Mono.Features}` next to its family. An app that renders its own text in `Font.Mono` under an inherited UI feature list should do the same.
