# Traducciones

El texto de origen es el **español** que está en el código; el inglés vive en
[`src/ArkanoBot.App/Localization/en.json`](../../src/ArkanoBot.App/Localization/en.json) (español → inglés) y lo
comparten la app WinUI y la WPF. Si falta una traducción se muestra el español.

- C#: `L.T("texto")` y `L.F("Instalando {0}...", nombre)`; los textos que llegan del motor del bot, `L.Bot(texto)`.
- XAML: `{loc:T Text='texto'}`.

Para añadir un texto: escríbelo en español en el código, añade su entrada en `en.json` y ejecuta
`node tools/i18n/wrap.js`, que envuelve los textos pendientes (`--check` sólo los lista).
