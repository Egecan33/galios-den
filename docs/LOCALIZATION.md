# Languages

Gabalio's Den reads in English, Turkish (Türkçe), German (Deutsch), Spanish (Español), French (Français), Italian (Italiano) and Brazilian Portuguese (Português). The player picks one on the naming sheet the first time, or later under Settings > Language. The choice is saved with the family, and the switch is live: the Hall, an open sheet and a fight redraw at once. `&lang=tr` (or `de`, `es`, `fr`, `it`, `pt`, `en`) in the page address picks the language for the web build and its loading screen. On a first launch with nothing saved, the game takes the browser's or the phone's language when it is one of the offered ones, else English.

Turkish was written and edited to read as a Turkish writer would write it. The German, Spanish, French, Italian and Portuguese tables were written and edited with the same care, but **no native speaker has reviewed them yet**.

## How it works

- **English stays in the code.** Every player-facing string is written in English where it is used, as before. The English text is the key.
- **Translation happens where text is drawn.** Every TextMeshPro label carries a `TextPipe` (a TMP text preprocessor). When the mesh is built, the pipe asks `Loc.Translate` for the label's text in the current language, so `label.text` still holds English and a language switch only redraws. Names, typed text, the `gfx=info` line and developer mode's "DEV" mark are marked `TextPipe.Keep` and never translated (DevHouse.cs and DevMark.cs are skipped by the string scanner, like PlaytestStock.cs).
- **Numbers are holes.** `Loc.Translate` first tries the exact text, then the text with its numbers taken out (`FLOOR 7` looks up `FLOOR {0}`), then the named templates (`{heir} fell in the den.`) matched backwards, then the text cut at tags, line breaks and ` · ` separators.
- **Sentences built from parts use `Loc.Format`, `Loc.Join` and `Loc.List`** at the call site, so the translation can reorder them. `Loc.Format("{heir} wed {spouse}.", ("heir", a), ("spouse", b))` returns the English sentence and remembers how it was built; the pipe rebuilds it in the current language.
- **Templates.** Slots are `{name}` or `{0}`. A slot can carry a modifier: `|upper`, `|lower`, `|cap`, and for Turkish the case endings `|gen |acc |dat |loc |abl |ins`, which attach the right ending with an apostrophe (`{heir|gen}` gives `Ayşe'nin`, `Kaan'ın`), numbers included (`{0|loc}` gives `3'te`). Portuguese has two of its own for names that bring an article: `|de` (`{home|de}` gives `da Cripta`) and `|mid` (the article small in mid sentence). French has `|de |le |un` (articles and elisions, `FrenchWords`). Plurals: `{n, plural, one {# potion} other {# potions}}`; the rules per language are in `LangRules.Plural`.
- **Language rules in one place** (`Core/Locale/LangRules.cs`): plural categories, Turkish upper and lower case (i/İ, ı/I), German ß, number formatting (dot thousands, comma decimals in tr, de, es, it and pt), and German nouns keeping their capital when a sentence lowers its first letter.
- **Fonts.** The game's own faces (Cinzel, Inter, IM Fell English) draw every letter in the tables; a test fails if one does not. Cinzel's small letters are small capitals with a dotless i, so Turkish text in the display face draws each `i` as a small `İ`.
- **The core stays engine-free.** `Loc`, `Translator`, `LocTable`, `LangRules`, `TurkishSuffix`, `FrenchWords` and `PortugueseArticle` live in `Core/Locale`; the tables are loaded by `Game/UI/Kit/LocTables.cs` from `Resources/Loc`.

## The tables

`unity/Assets/GaliosDen/Resources/Loc/<code>.txt`, one per language, in gettext PO form:

```
#. note for the translator
#: Game/UI/Hall/SettingsSheet.cs:140
msgctxt "board"
msgid "OPEN"
msgstr "AÇIK"
```

`msgid` is the English text exactly as the code writes it (numbers as `{0}`, `{1}` in order). `msgctxt` is optional: use it when one English word needs two translations, and set `TextPipe.On(label).Context` on the label. Any PO editor (Poedit and others) opens these files.

## Adding a string

1. Write the English in the code as usual. If the sentence is built from parts, build it with `Loc.Format` / `Loc.Join` / `Loc.List`, never with `+` across a word boundary.
2. Run the report (below). The new string shows in `missing-<lang>.tsv`.
3. Add an entry to each table, following the glossary for the language.
4. If the text is not for the player (an id, a log line), add it to `docs/localization/ignore.txt` instead.

## Adding a language

1. Add the code to `Loc.Offered` (`Core/Locale/Loc.cs`); the language must already exist in `Core/Locale/Languages.cs` (names and letters).
2. Create `Resources/Loc/<code>.txt` and a glossary `docs/localization/glossary.<code>.md`.
3. Add the code to `LocReportTests` (completeness) and the per-language layout tests in `HomeLayoutTests`.
4. Add the loading-screen words to `unity/Assets/WebGLTemplates/GaliosDen/index.html`.
5. A language is offered only when its table is complete: the completeness test fails otherwise.

## The missing report

The core suite walks every catalog and scans the source for string literals, then checks each against each table:

```bash
docker run --rm -v "$PWD":/src -w /src -e LOC_REPORT=/src/unity/Temp/LocReport \
  mcr.microsoft.com/dotnet/sdk:8.0 dotnet test unity/CoreTests/GaliosDen.Core.Tests.csproj --filter LocReport
```

It writes `unity/Temp/LocReport/inventory.tsv` (every string, its source and whether each language has it) and `missing-<lang>.tsv`. `Every_player_facing_string_has_an_entry` fails and prints the list while anything is missing; the other tests check that every entry keeps its slots and tags, that no translation is left in English, and that the game is called "Gabalio's Den" everywhere.

What the static scan cannot see shows at runtime: run the PlayMode suite with `GALIOSDEN_LANG=tr` (pins the language for the whole run) and read `unity/Gallery/LocReport/runtime-tr-missing.txt`. With `GALIOS_OVERFLOW=1` as well, `OverflowGallery` renders every screen at seven phone sizes in that language and lists every cut or overflowing line in `unity/Gallery/overflow/problems.txt`.

## Glossaries and style

- [Türkçe](localization/glossary.tr.md), [Deutsch](localization/glossary.de.md) (not native-reviewed), [Español](localization/glossary.es.md) (not native-reviewed), [Français](localization/glossary.fr.md) (not native-reviewed), [Italiano](localization/glossary.it.md) (not native-reviewed), [Português](localization/glossary.pt.md) (Brazilian, not native-reviewed).
- The name **Gabalio's Den** is never translated. People's names (heirs, houses, the credits) stay as written.
- Address the player informally: sen, du, tú, tu, tu, você.
- Turkish: no suffix glued to a slot that holds a common noun; use a case marker only on names and numbers. No plural after a number ("3 iksir"). The verb goes last.
- German: nouns capitalised, compounds or soft hyphens for long words, gender handled by rewording rather than by guessing an article before a slot.
- Spanish: opening ¿ and ¡, agreement, neutral international vocabulary, no article before a slot of unknown gender.
- French: articles and elisions before a slot come from `FrenchWords` (`{heir|de}`: "de Kaan", "d'Ayşe"; `{killer|un|de}`: "d'une goule", "du Colosse d'os"), a new creature goes into its word list; a no-break space before ; : ! ? % and inside « »; nothing agrees with a person, whose sex the game does not know.
- Italian: passato remoto in the chronicle (it needs no gender), no article and no joined preposition (dell', alla) before a slot, percentages without a space.
- Portuguese: Brazilian; no participle for an heir of unknown gender ("caiu", never "foi morto"), `de` joined to an article only through `|de`, percentages without a space.
- Buttons, tabs and chips must stay short; a lesson that names a button uses the button's own word.
