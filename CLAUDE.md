# EasyCash&Tax — Migration MFC/C++ → C#/WPF

## Zeichensatznutzung in-code

Verzichte nach Möglichkeit auf exotische Sonderzeichen wie das Pfeil-Symbol "→" und 
benutze eher aus ASCII-Zeichen zusammengesetzte Pendants wie "-->".
Oder in Kommentaren, um Code optisch zu trennen, benutze einfach eine Zeile mit vielen 
Bindestrichen oder Gleichheitszeichen, z.B.
"// ----------------------------------------------------------"

## Projekt-Kontext

EasyCash&Tax ist eine 25 Jahre alte MFC-MDI-Buchhaltungs-Anwendung
(EÜR-Fibu) von Thomas Mielke. Quelle:
https://github.com/Thomas-Mielke-Software/EasyCash. Ziel: Schritt für
Schritt zu einer hybriden C#/.NET-Architektur überführen, wobei das
alte MFC-Programm weiterhin baubar und lauffähig bleibt
(`USE_ECTENGINE`-Switch).

Lokales Arbeitsverzeichnis: `C:\Users\mielk\Work\EasyCash-ectengine-mit-opus46`
Mach die änderungen immer (auch) direkt im arbeitsverzeichnis.
Git-Branch, auf dem gearbeitet wird: `ectengine-mit-opus46` (Fork von `master`).

## Build-Umgebung

- **Visual Studio 2022**, Toolset v143
- **C++**: MultiByte (NICHT Unicode), Win32 (32-bit)
- **.NET Framework 4.8** für ECTEngine, ECTViews, ECTBridge
- Kommentare + TRACE-Ausgaben **in Deutsch**, plain ASCII / Latin-1
  (keine Umlaute in Strings, sonst Mojibake bei TRACE/Native-Concat)

## Architektur

```
EasyCash.exe (MFC, native)
    ↓ linkt
ECTBridge.lib (C++/CLI Mixed-Mode)
    ↓ enthält native ECTIFace + #using
ECTEngine.dll (C#, .NET 4.8)         — reine Logik (decimal-basiert)
ECTViews.dll  (C#/WPF, .NET 4.8)     — BuchungView + Journal+Navigation

EasyCTX.ocx (ActiveX, MFC)            — alter Plugin-Container
    ↓ linkt
ECTBridge.lib                         — ja, dieselbe lib
```

Das ECTIFace-Subprojekt ist deprecated und soll in diesem Branch i.d.R. nicht angerührt, sondern durch ECTBridge ersetzt werden.
Nur wenn es nicht anders geht, um Kompatibilität zu erhalten, darf ECTIFace noch geändert werden.

### Interop-Mechanik

- **Pointer-Map** in `EngineHost`: gcroot-Dictionary `<IntPtr, Buchung^>`
  wird beim Sync gefüllt. Free inline functions `GetEngine(bridge)`,
  `FindManagedFor(bridge, ptr)`, `FindManagedIndexFor(bridge, ptr)`
  in einem Header lösen das `dllexport`/`__clrcall`-Konflikt-Problem.
- **`CEasyCashDocBridge`** ist die Brücke zwischen native CEasyCashDoc
  und managed BuchungsDocument. `SyncNativeToManaged()` /
  `SyncManagedToNative()` synchronisiert beide Welten.
- **`NativeInit.cpp`** mit globalem ctor stellt sicher, dass die
  managed Engine vor dem ersten nativen Zugriff initialisiert ist.

## Verzeichnis-Layout

```
EasyCash/
  ECTEngine/ECTEngine/         — C# Engine (Buchung, Document, AfA, …)
  ECTViews/ECTViews/           — WPF UserControls + ViewModels
    Views/                       — XAML-Dialoge
      BuchungView.xaml           — Buchungs-Eingabe-Dialog
    ViewModels/
      BuchungViewModel.cs
      BuchungViewModel.Gruppen.cs — aktive Vorlage, Vorschau, Bearbeiten
      BuchungViewModel.Felder.cs  — Zusatz-Felder + Original-Feld-Regeln
      ZusatzFeldViewModel.cs      — Feld-, Zustands- und Zeilen-VMs
      IconListItem.cs
    Hilfe/                       — Benutzer-Anleitungen (Markdown, eingebettet)
      Buchungsvorlagen.md        — Doku der Buchungsvorlagen
      MarkdownDokument.cs        — Markdown nach FlowDocument
      HilfeFenster.xaml(.cs)     — Anzeige (nicht modal, Inhalt + Suche)
    Journal/                     — Journal+Navigation
      JournalView.xaml(.cs)
      JournalRow.cs              — Datenklassen pro Zeilentyp
      JournalFilter.cs           — Filter-Optionen + Modus-Enum
      JournalViewModel.cs        — Filter, Build, Scroll-Methoden
      JournalRowStyleSelector.cs — Style+Zebra
      JournalEmbed.cs            — HwndSource-Hosting für MFC-Parent
      NavigationView.xaml(.cs)
      NavigationItem.cs
      NavigationViewModel.cs
    Dauerbuchungen/              — Dauerbuchungs-Verwaltung + Ausführen-Abfrage
      DauerbuchungenView.xaml(.cs)          — Liste + Editor (modal)
      DauerbuchungenViewModel.cs            — arbeitet auf doc.Dauerbuchungen
      DauerbuchungenAusfuehrenView.xaml(.cs) — "ausführen bis Monat/Jahr"
    UstAbgleich/                 — Abgleich der Kontenzuweisungen USt-Voranmeldung/
                                   -Erklärung (Namespace ECTViews.UstAbgleichUi,
                                   Regeln in ECTEngine/UstAbgleich.cs)
      UstAbgleichView.xaml(.cs)  — Liste + Vorschläge, Auswahl als Kontextmenü
      UstAbgleichViewModel.cs    — Zeilen, Optionen, Übernehmen
    Stammdaten/                  — Betriebe-/Bestandskonten-/Mandanten-Verwaltung
      StammdatenVerwaltenView.xaml(.cs) — Verwaltung + Auswahl (alle 3 Typen)
      StammdatenVerwaltenViewModel.cs   — abstrakt + Betriebe/Bestandskonten
      MandantenVerwaltenViewModel.cs    — In-Memory-Liste (App-Profil!),
                                          FolderBrowserDialog (WinForms)
      IconAuswahlView.xaml(.cs)  — wiederverwendbarer Icon-Picker
      IconKatalog.cs             — Icon-Namen (Spiegel von IconAuswahl*.cpp)
      UnternehmensartView.xaml   — Betriebsdaten (Tab-getrennter ini-Wert)
      AnfangssaldoView.xaml      — Anfangssaldo (SaldoJJJJ des Vorjahres)
    Druck/                       — WYSIWYG-Druck (WPF, FixedDocument)
      DruckDokument.cs           — Pagination, Kopf-/Fußzeile, PrintDialog,
                                   Seitenansicht-Aufruf
      JournalDruckBauer.cs       — druckt die JournalRow-Listen des VM
      BerichtDruckBauer.cs       — druckt die Formlos-Berichte
      DruckVorschauFenster.xaml  — DocumentViewer-Seitenansicht
                                   (In-Memory-XPS-Roundtrip, sonst findet
                                   das Such-Feld nichts; Druck-Kommando
                                   umgeleitet auf DruckDokument.Drucke)
      DateiPromptVorbelegung.cs  — belegt das Dateinamen-Feld des
                                   "Druckausgabe speichern unter"-Prompts
                                   (Microsoft Print to PDF) per WM_SETTEXT
                                   mit dem Jobnamen vor. Windows übernimmt
                                   den Jobnamen dort NICHT selbst (getestet
                                   Win11 26200); der Prompt läuft aber
                                   in-process (32+64bit verifiziert),
                                   darum kann ein Watcher-Thread das
                                   Edit-Feld (#32770/ID 1001) setzen
    Berichte/                    — Formlos-Ansicht (EÜR/USt/Kontenplan)
      BerichtView.xaml(.cs)      — Vollflächen-Ansicht + Zoom/Strg+P
      BerichtViewModel.cs        — projiziert ECTEngine.Bericht auf Zeilen-VMs
      BerichtEmbed.cs            — HwndSource-Hosting (Muster JournalEmbed)
    Formulare/                   — WPF-Formular-Modi (.ecf: EÜR/USt/UVA/AT)
      FormularLayout.cs          — Promille->DIP (EINE Klasse für Ansicht
                                   UND Druck = WYSIWYG; Font-Kalibrierung)
      FormularView.xaml(.cs)     — Seiten (PNG-Scan + Feldwerte) + Leiste
                                   + Designer (Drag/Dialoge/Kontextmenü)
      FormularViewModel.cs       — Rechner-Anbindung, Seiten-/Feld-VMs,
                                   Zoom als ScaleTransform, Designer-Modus
      FormularFeldDialog.xaml    — Feld-Eigenschaften (Pendant CFormularfeld)
      FormularAbschnittDialog.xaml — Abschnitts-Editor
      FormularEmbed.cs           — HwndSource-Hosting (Muster BerichtEmbed)
    Resources/
      icons.bmp                  — Sprite mit Betrieb-Icons (32x32 horiz.)
      icons_bestandskonten.bmp   — Sprite mit Bestandskonto-Icons
    IconSpriteSplitter.cs        — Auto-Detect Icon-Größe aus Sprite-Höhe
    GemeinsameStile.xaml         — app-weite Button-Stile (PrimaryButtonStyle/
                                   SecondaryButtonStyle, per MergedDictionaries
                                   einbinden; genutzt von BuchungView +
                                   Stammdaten-Dialogen)
    ViewHost.cs                  — statische Listen (BetriebeNamen etc.)
  ECTBridge/                   — C++/CLI Mixed-Mode
    ViewExports.h(.cpp)          — ECT_ShowBuchungBearbeitenDialog,
                                   ECT_SetzeBetriebeUndBestandskonten, …
    JournalExports.h(.cpp)       — ECT_JournalEinbetten, ECT_NavigationEinbetten,
                                   ECT_JournalAktualisiere, ECT_JournalSetzeZoom,
                                   ECT_JournalDrucken + Druck-Callback (Strg+P)
    BerichtExports.h(.cpp)       — ECT_BerichtEinbetten/-Aktualisiere/-Drucken
                                   (Formlos-Ansicht)
    FormularExports.h(.cpp)      — ECT_FormularEinbetten/-Wechsle/-Aktualisiere/
                                   -Drucken + ECT_FormularVergleichsdump
                                   (Golden-Master nativ/managed, Debug)
    DemoModus.h(.cpp)            — Demo-Modus: Sandkasten-Verzeichnis,
                                   Beispieldokument, Sperr-Rückfrage
    EasyCashDocBridge.h          — CEasyCashDocBridge + GetEngine(bridge)
```

## Wichtige Konventionen

### Beträge: Locale-Verhalten (Waehrungsformat)

Beträge/Prozente auf der C#-Seite laufen IMMER über
`ECTEngine.Waehrungsformat` — KEIN hartkodiertes de-DE:
- **Anzeige + Persistenz**: `Betrag()` / `BetragOhneGruppierung()` /
  `Zahl()` formatieren mit `CurrentCulture` (Pendant zur
  DEZIMALKOMMA/TAUSENDERTRENNER-Mechanik: NativeInit.cpp holt
  LOCALE_SDECIMAL etc., currency_to_int/int_to_currency nutzen sie —
  native Leser verstehen so die von WPF geschriebenen ini-Werte).
- **Parsen**: `TryParse()` / `TryParseProzent()` sind locale-FREI und
  tolerant (deutsch "1.234,56", schweizerisch "1'234.56", englisch
  "1,234.56") — wichtig beim Mandanten-Umzug zwischen Systemen.
  Regel: rechts stehender Trenner = Dezimal; einzelner Punkt/Komma =
  Dezimal; mehrfach = Gruppierung; Apostroph/Leerraum = Gruppierung.
- **Ausnahme**: die Formelsprache der Buchungsgruppen-Vorlagen
  (FormelParser) bleibt bewusst locale-fest — Formeln sind portable
  Vorlagen-Daten, Komma UND Punkt gelten dort immer als Dezimaltrenner.

### XAML-Stolperfallen

- `BooleanToVisibilityConverter` MUSS **ganz oben** in `<Resources>`
  stehen, weil WPF Resources sequenziell parst. DataTriggers, die ihn
  via `StaticResource` nutzen, müssen DANACH definiert werden.
- `XAML-Kommentare dürfen kein '--' enthalten** (XML-Strenge). Statt
  `--- Section ---` darum `[Section]` schreiben.
- **TextWrapping="Wrap" in einer ListBox** braucht drei Dinge zusammen:
  1. `ScrollViewer.HorizontalScrollBarVisibility="Disabled"` an der ListBox
  2. `HorizontalContentAlignment="Stretch"` am ListBoxItem-Style
  3. `Width="*"` an der Spalte (nicht `Auto`)
- **`VirtualizingPanel.ScrollUnit="Pixel"`** wenn vertikales Zentrieren
  per `ScrollViewer.ScrollToVerticalOffset()` funktionieren soll —
  Default ist `Item`, dann sind `VerticalOffset`/`ViewportHeight` in
  Item-Counts statt Pixel.

### C++/CLI-Stolperfallen

- **C++/CLI-Lambdas können keine managed Variablen capturen** und
  können auch nicht direkt einem `System::Action<T>`-Delegate
  zugewiesen werden. Lösung: `ref class` mit IntPtr-Feldern und
  Member-Methoden, die als Delegate-Targets dienen
  (`gcnew System::Action<T>(handler, &Klasse::OnXxx)`).
- **`#using <System.dll>`** in jedem File, das `INotifyPropertyChanged`
  oder andere System-Typen referenziert.
- **`/clr`** und **kein PCH** für jede C++/CLI-Datei.

### Win32-Hosting-Stolperfallen

- WPF in einer `CScrollView` hosten **funktioniert nicht zuverlässig**
  (Scroll-Mechanik kollidiert mit HwndSource). Stattdessen den
  **Splitter-Parent** nehmen und das WPF-HWND mit den
  Splitter-Koordinaten der Pane positionieren.
- **`WS_CLIPCHILDREN` darf NICHT am `CSplitterWnd` gesetzt sein** —
  `CSplitterWnd::StartTracking()` macht XOR-Drawing für die
  Drag-Vorschau, das funktioniert mit `WS_CLIPCHILDREN` nicht
  (ASSERT in winsplit.cpp 1143).
- **Native Pane-Views per `ShowWindow(SW_HIDE)` verstecken** wenn
  WPF sie überlagert, sonst malt ihr `OnDraw` ständig drüber.
- **`OnDraw` und `OnUpdate`** der nativen View müssen einen
  `IstJournalWpfAktiv()`-Frühausstieg haben, sonst Race Conditions.
- **`Window.GetWindow(this)` liefert in gehosteten Views NULL** — es gibt
  keinen WPF-Window-Vorfahren. Zwei Fehlerbilder, beide schon passiert:
  `MessageBox.Show(null, …)` wirft eine ArgumentNullException, und ein
  Dialog ohne Owner rutscht hinter das Hauptfenster. Besitzer muss das
  native **Top-Level**-Fenster sein; die HwndSource selbst ist ein
  KIND-Fenster und taugt nicht (`GetAncestor(GA_ROOT)`). Deshalb: Dialoge
  aus gehosteten Views IMMER über `ECTViews/DialogBesitzer.cs`
  (`DialogBesitzer.Setze(dialog, view)`), nie den Owner selbst herleiten.
  Ein Test wacht darüber (`DialogBesitzerKonventionTests`).
- **MFC frisst Strg+C/V/X/Z/A vor dem WPF-Textfeld**: Die
  Accelerator-Tabelle `IDR_MAINFRAME` belegt diese Kombinationen
  (ID_EDIT_COPY/PASTE/CUT/UNDO und Strg+A = "Ausgabe buchen"), dazu
  Strg+Einfg / Umschalt+Einfg / Umschalt+Entf. `TranslateAccelerator` in
  `CMDIFrameWndEx::PreTranslateMessage` schnappt sie sich, BEVOR das
  eingebettete WPF-Fenster sie sieht — in den Einstellungen ließ sich
  darum weder kopieren noch einfügen. Fix: `CMainFrame::PreTranslateMessage`
  gibt für genau diese Tasten `FALSE` zurück (= nicht behandelt, normal
  zustellen), sobald `ECT_WpfTextfeldHatFokus()` meldet, dass der
  WPF-Tastaturfokus in einem Textfeld steht (managed in
  `ViewHost.TextfeldHatFokus()`: `TextBoxBase`/`PasswordBox`/editierbare
  `ComboBox`, dazu Dokument-Ansichten mit markierbarem Text --
  FlowDocumentReader/-ScrollViewer/DocumentViewerBase als Vorfahr, also
  Anleitung und Seitenansicht; das gilt auch für NICHT eingebettete
  WPF-Fenster, weil `CWinThread::PreTranslateMessage` jede Nachricht des
  Threads am Hauptfenster vorbeiführt). Außerhalb von Textfeldern (Journal-Liste) bleibt es bei
  den Accelerators, Strg+A bucht dort weiter eine Ausgabe. Betrifft
  ALLE eingebetteten Ansichten, nicht nur die Einstellungen.
- **`UpdateSourceTrigger=LostFocus` greift beim Wegklicken nach MFC nicht**
  (Default von `TextBox.Text`): LostFocus ist LOGISCHER Fokus. Klickt man aus
  einem Textfeld einer eingebetteten Ansicht in ein MFC-Fenster (Ribbon,
  Buchen-Knopf) oder wird die HwndSource abgebaut, geht nur der
  Tastatur-Fokus verloren -- die Bindung schreibt nie zurück (passiert:
  umbenanntes Konto kam nirgends an). Die Einstellungen übernehmen darum in
  `EinstellungenView` zusätzlich bei `LostKeyboardFocus` und Enter, und
  `EinstellungenEmbed.Abloesen` ruft vor dem Dispose
  `UebernimmOffeneEingabe()`. `VerstecktEinstellungenWpf` löst darum ERST
  ab und synchronisiert DANN managed --> nativ. Andere eingebettete Ansichten
  mit LostFocus-Bindungen brauchen dasselbe.
- **WPF-Ausschneiden schneidet nicht aus** (Strg+X, Umschalt+Entf,
  Kontextmenü -- Text landet in der Zwischenablage, bleibt aber stehen):
  WPF kopiert per `OleSetClipboard` + `OleFlushClipboard`, und der Flush
  scheitert auf manchen Systemen dauerhaft mit 0x800401D0
  (CLIPBRD_E_CANT_OPEN; gemessen auch in einem reinen WPF-Testprogramm).
  WPF schluckt den Fehler und bricht Cut VOR dem Löschen ab; Kopieren
  scheint zu klappen, der Text verschwindet aber mit dem Programmende.
  Fix: `ECTViews/TextBoxZwischenablage.cs` -- Klassen-Befehlsbindungen für
  Copy/Cut an `TextBox` (vor WPFs eigener an `TextBoxBase`), schreiben per
  Win32 `SetClipboardData(CF_UNICODETEXT)`, registriert per
  Modul-Initialisierer (läuft vor jedem ECTViews-Code, egal über welchen
  Einstieg). FlowDocument-Viewer lassen sich so NICHT abfangen (WPF
  registriert dort auf denselben Typ, seine Bindung kommt zuerst) -- das
  Hilfefenster nimmt `CommandManager.AddPreviewExecutedHandler`.

### ViewHost / Listen-Cache

`ViewHost` hält statische Listen + Sprite-Bitmaps:
- `BetriebeNamen`, `BetriebeIcons` (Indizes als Strings)
- `BestandskontenNamen`, `BestandskontenIcons`
- `SpriteBetriebe`, `SpriteBestandskonten` (BitmapSource)

Werden via `ECT_SetzeBetriebeUndBestandskonten` einmal pro Session
gesetzt. ECTViews-Resources für die Sprites müssen **Build Action =
"Eingebettete Ressource"** haben (NICHT "Ressource") — funktioniert
robuster in hosted-WPF-Szenarien.

## Aktueller Stand

### ECTEngine (komplett)
- `Betrag` (decimal), `Buchung`, `BuchungsDocument`
- `AfaCalculator.GetBuchungsjahrNetto`, `Restwert`-Heuristik
- `ErweiterungStore` für `UrspruenglichesKonto` u.a.

### ECTViews — BuchungView (komplett)
- Validierung pro Feld + global
- AfA-Heuristik: Restwert auto + editierbar (User kann übersteuern)
- 0%-Hinweis bei degressiv+Satz=0+Jahre<99 (alle Setter triggern)
- Betriebe/Bestandskonten als ListBox mit Icons (statt ComboBox)
- Validierung "bitte auswählen" wenn Liste sichtbar aber leer
- Auto-Hide der Listen wenn keine Daten gesetzt
- `IstBearbeitung` als notifying Property mit `OkButtonText`
  ("Buchen" / "Speichern")
- **Konto muss zum Kontenrahmen gehören** (Stand 2026-11-17): `KontoError`
  (live, roter Text unter der Konto-Auswahl, blockiert das Buchen), wenn das
  Konto nicht in `Einstellungen.Einnahmen-/AusgabenKonten` steht -- z.B. nach
  Umbenennen in den Einstellungen. Die Liste zeigt nur noch den Kontenrahmen
  (früher kamen alle in Buchungen vorkommenden Namen dazu); das Altkonto einer
  bearbeiteten Buchung wird angehängt, damit es sichtbar bleibt.
- **Umbenennen eines Kontos** (KontenPage): Rückfrage, ob die Buchungen und
  Dauerbuchungen des geöffneten Jahres (dazu `UrspruenglichesKonto` der
  AfA-Abgänge) mitgehen; danach `BuchungenGeaendert` --> Bridge
  `OnBuchungenGeaendert`: SOFORT `SyncManagedToNative` + Modified-Flag +
  `UpdateAllViews` (das nächste Update synchronisiert sonst nativ --> managed
  und die Änderung wäre weg). Andere Jahresdateien bleiben, wie in v3.
  Ist im geöffneten Jahr nichts betroffen (oder kein Dokument offen), kommt
  stattdessen eine Rückfrage mit dem Archiv-Hinweis; "Nein" nimmt den Namen
  zurück (`SetzeNameOhneRueckfrage`). Ausnahme: das erste Benennen eines in
  dieser Sitzung angelegten Kontos ("Neues Konto" --> Name).
- **Laufende Belegnummern** (Stand 2026-12-10, Port aus `buchendlg.cpp`):
  Logik in `BuchungsDocument.BelegnummerVorschlag/-Kurzwahl/
  VermerkeVergebeneBelegnummern` (Tests `BelegnummernTests`). Format wie v3
  "E0001"/"A0001", nur bei eingeschalteter Einstellung (sonst leeres Feld).
  Wechsel Einnahme/Ausgabe tauscht den Vorschlag, solange das Feld noch ihn
  (oder nichts) enthält -- eine eigene Eingabe bleibt. Ein einzelnes "B"/"K"
  wird zur Bank-/Kassennummer, Fokus springt ins Konto. Weitergezählt wird
  im VM bei OK/Weiterbuchen, wenn die aktuelle Nummer in einer gebuchten
  Buchung vorkommt (auch "A0042/1" aus einem Beleg-Template; E nur bei
  Einnahmen, A nur bei Ausgaben) -- also auch beim Bearbeiten/Kopieren mit
  neuer Belegnummer (v3 zählte dort nicht weiter, Bedingung `!m_ppb`). Die
  Kopier-Wege in der Bridge belegen nur noch vor, zählen nicht selbst.
- **Weiterbuchen frischt die Ansicht auf** (Fix 2026-12-10): der Handler
  ruft auch `JournalEmbed.AktualisiereAlle` (vorher nur das alte modale
  Journal), und `ECT_ShowBuchungDialog` liefert TRUE, wenn vor einem
  Abbrechen weitergebucht wurde -- sonst blieb die Buchung unsichtbar.
- **Feld-Reihenfolge**: Beschreibung steht VOR Betrag/MWSt (anders als im
  MFC-Original) — die Wahl einer Buchungsvorlage setzt die MWSt., ist der
  Betragseingabe also logisch vorgelagert.
- **Datumszeile wie nativ**: Auto-Feldwechsel beim Volltippen (2 Ziffern
  Tag/Monat, 4 Jahr; Pendant zu `OnChangeDatumTag/-Monat/-Jahr`) — nächstes
  Feld nach dem Datum ist hier die Beschreibung. Häkchen "änderbar" direkt am
  Jahresfeld (Pendant `IDC_JAHR_ENABLED`) schaltet es frei und schreibt
  dieselbe globale Einstellung `[Allgemein]JahresfeldAktiviert` wie
  Einstellungen -> Allgemein; Vorbelegung bleibt immer das Buchungsjahr.
  Die drei Felder binden den **rohen Text** (`DatumTagText` etc.), nicht den
  Zahlenwert: eine int-Bindung formatierte während des Tippens zurück, aus
  "01" wurde sofort "1" — die führende Null verschwand und der Feldwechsel
  kam nie zustande. Die int-Properties sind nur noch Sicht auf den Text
  (kein Clamping mehr, unsinnige Werte meldet `ValidiereDatum`).
  Das Häkchen ist `IsTabStop=False` (es säße sonst mitten im Eingabefluss)
  und per Zugriffstaste **Alt+N** erreichbar. Ein "ganz ans Ende der
  Tab-Folge" gibt es in WPF nicht geschenkt: der Default-`TabIndex` ist
  `int.MaxValue`, ein Element ans Ende zu sortieren hieße, allen anderen
  Bedienelementen des Dialogs (inkl. der dynamischen Gruppen-Zeilen)
  explizite Indizes zu geben.
- **Alt-Kürzel für die Icon-Listen**: Alt+1..Alt+9 und Alt+0 wählen die
  ersten zehn Bestandskonten, Strg+Alt+Ziffer die ersten zehn Betriebe
  (Pendant zu `IDC_ALT1..IDC_ALT6`/`BuchenDlg::OnAlt`, dort noch als kleine
  "&1"-Knöpfe unter den Listen). Solange Alt gedrückt ist, blenden die
  Einträge ihr Kürzel als Schild ein (`IconListItem.Hotkey` +
  `BuchungViewModel.AltHinweiseSichtbar`, gesetzt aus dem Code-Behind).
  Alt kommt in WPF als `Key.System` herein — die echte Taste steht in
  `KeyEventArgs.SystemKey`. Zugriffstasten sind in WPF NICHT abgeschafft:
  Unterstrich im `Content` (`"ä_nderbar"` -> Alt+N), Unterstreichung
  erscheint beim Alt-Druck; nur freie Kombinationen wie Alt+Ziffer muss man
  sich selbst greifen (und `e.Handled` setzen, sonst piept Windows).
  Drei Fallstricke, alle in `BuchungView.xaml.cs` behandelt:
  1. **Strg+Alt IST AltGr** (Windows schickt linkes Strg + rechtes Alt).
     Ohne Prüfung auf `Keyboard.IsKeyDown(Key.RightAlt)` fräße das
     Betriebs-Kürzel die AltGr-Zeichen der deutschen Tastatur
     (AltGr+8 = `[`, AltGr+7 = `{`, AltGr+3 = `³` …).
  2. **Losgelassenes Alt muss verschluckt werden** (`e.Handled` im
     `PreviewKeyUp`): sonst macht `DefWindowProc` daraus `SC_KEYMENU` und
     schaltet das Fenster in den Menü-Modus. Da der Dialog keine Menüleiste
     hat, landet die Auswahl unsichtbar auf dem SYSTEMMENÜ — der nächste
     Druck auf Return (z.B. im Beschreibungsfeld) klappt es dann auf statt
     zu buchen. Alt+Leertaste erreicht das Systemmenü weiterhin.
  3. Der Ziffernblock bleibt bewusst frei (Alt+Zahlencode-Eingabe).
- `MinWidth=480 MinHeight=640 Width=800 SizeToContent=Height
  ResizeMode=CanResizeWithGrip`; Eingabe-Boxen in einem ScrollViewer,
  Knöpfe fest darunter, MaxHeight = Arbeitsbereich (siehe "Erweiterbarer
  Buchen-Dialog")

### ECTViews — Journal+Navigation (komplett)
- 4 Modi: Datum (0), Konten (1), Bestandskonten (2), Anlagenverzeichnis (3)
- Adaptive Belegspalte: `Width="Auto"` mit `SharedSizeGroup`,
  MaxWidth = 1/4 der ListBox-Breite (gesetzt vom Code-Behind)
- Mehrzeilige Beschreibungs-Spalte (`TextWrapping="Wrap"`)
- Vertikales Zentrieren beim Navigations-Klick (eigener Algorithmus
  mit `ContainerFromItem` + `TransformToAncestor` + `ScrollToVerticalOffset`,
  funktioniert dank `ScrollUnit=Pixel`)
- Zebra-Streifen, gelbe Selektion, Doppelklick → Bearbeiten,
  Kontextmenü mit Ändern/Löschen/Kopieren/Kopieren-mit-Beleg
- Modus-abhängige Saldo-Spalte (Bestandskonten zeigt sie, andere
  Modi: 0px breit über `MinWidth=MaxWidth=0`-Binding an
  `JournalViewModel.SaldoSpaltenBreite`)
- Navigation rechts (passt zum CExtSplitter-Layout: Pane 0 = View,
  Pane 1 = Navigation). Klick auf einen Monat scrollt nur (wie nativ);
  liegt er aber AUSSERHALB eines aktiven Monats-/Quartalsfilters, wird der
  Filter umgestellt (`MonatsFilterAendern` ->
  `ECT_JournalRegistriereMonatsFilterWechsel` ->
  `CEasyCashView::JournalWpfMonatsFilterWechsel`, Hinweis in der Statuszeile)
- **Konto-Spalte im Journal nach Datum** (Stand 2026-12-10): Unterspalte
  RECHTS IN der Beschreibungszelle (Ansicht + Druck), damit die
  Spaltenindizes gleich bleiben. Schalter `[Allgemein]JournalKontospalte`
  (`GlobaleEinstellungen.JournalKontospalte`, bool?: 1 immer / 0 nie /
  2 automatisch = Default), Tri-State-Checkbox in Einstellungen -->
  Allgemein, dazu Untermenü "Konto-Spalte" im Journal-Kontextmenü.
  Breite = längster Kontoname, höchstens 40 % des Beschreibungsplatzes;
  Automatik (`ECTEngine/KontoSpaltenHeuristik.cs`, Tests
  `KontoSpaltenHeuristikTests`): auch MIT Spalte dürfen höchstens 5 % ALLER
  Beschreibungen umbrechen, sonst wird sie schmaler (Namen mit "...",
  Tooltip) und unter ~10 Zeichen ausgeblendet -- bei großem Zoom
  verschwindet sie also von selbst. Die Regel muss MONOTON in der Breite
  bleiben (feste Bezugsbreite = Beschreibung an der 5-%-Grenze, genau ein
  `Umschaltpunkt`, ein Test fährt alle Breiten ab). Die erste Fassung
  zählte nur "zusätzliche" Umbrüche gegenüber dem aktuellen Platz und
  flackerte beim Ziehen am Fensterrand. Bei aktivem Konto-Filter gibt es sie
  nie (auch nicht bei "immer"); stattdessen nennt die Abschnitts-Überschrift
  das Konto ("EINNAHMEN für 2025 - Konto: Honorare", `KontoFilterAnzeige`,
  derselbe Text im Druck-Untertitel). Textbreiten misst das VM nur nach
  Neuaufbau/Zoom (`MesseKontoSpaltenTexte`), beim Größenändern
  (`ListenBreite` aus dem Code-Behind) wird nur neu gerechnet.
- **Betragsspalten nach Inhalt** (Netto/USt-Betrag/Brutto/Saldo, im
  Anlagenverzeichnis alle Geldspalten): `BerechneBetragsSpalten()` misst den
  längsten angezeigten Betrag (Consolas, darum genügt die Zeichenanzahl) und
  die Spaltenköpfe; der Druck übernimmt die Breiten normiert
- **Schriftgrößen/Zoom (Stand 2026-07-13)**: alle "festen" Spaltenbreiten
  (Icon/Datum/Brutto/AfA + Saldo/Steuer), Icon-Größen und die
  Abschnittstitel-Schriften kommen als skalierende VM-Properties
  (`Skala = Schriftgroesse/13`, `SkalierungAktualisieren()`) — nichts
  mehr hartkodiert, sonst Text-Abschneiden bei großer
  `Bildschirmschriftgroesse` bzw. Zoom > 100%. Die Icons werden auf
  exakt EINE Textzeilenhöhe skaliert (`IconGroesse` = FontSize x
  LineSpacing der FontFamily), damit die Textzeile die Zeilenhöhe
  bestimmt — größere Icons blähen die Zeile auf und der oben
  ausgerichtete Text säße bei kleinen Schriften sichtbar zu hoch.
  `JournalSchriftgroesse()` (easycashview.cpp) rechnet Punkt -> DIP
  (pt x 96/72), analog zum nativen `MulDiv(pt, LOGPIXELSY, 72)`.
  Zoom-Tasten (Strg-)'+'/'-' und Strg-Mausrad fängt das WPF-Journal
  selbst ab (die native View hat im WPF-Modus keinen Tastatur-Fokus
  mehr) und meldet sie über das `ZoomAendern`-Event ->
  `ECT_JournalRegistriereZoomAenderung`-Callback ->
  `CEasyCashView::JournalWpfZoomAenderung` an `SetzeZoomfaktor()`
  (Profil-Persistenz, Statuszeile, Broadcast an alle Journals).

### ECTBridge / Embedding (komplett)
- `ECT_JournalEinbetten(parent, x,y,w,h, doc, modus, zoom)` →
  HwndSource als Kind des Splitters, gibt das HWND zurück
- `ECT_NavigationEinbetten(parent, x,y,w,h, hwndJournal)` →
  zweite Pane, an dieselbe ViewModel-Hierarchie gehängt
- Eventhandler-Verdrahtung in `JournalEventHandler` (ref class)
- `ECT_JournalSetzeZoom(pt)` für `OnZoomfaktor*`
- `ECT_JournalAktualisiere(...)` für Filter-Änderung
- `ECT_JournalAlleAbloesen()` zum Aufräumen

### Integration in EasyCashView (in den 4 Journal-Modi aktiv)
- `OnViewJournalDatum/Konten/Bestandskonten/Anlagenverzeichnis`:
  per `USE_ECTENGINE` neuer Pfad ruft `ZeigeJournalWpf(modus)`
- `ZeigeJournalWpf` bettet WPF in Splitter-Parent ein, versteckt
  CEasyCashView+CNavigation per `SW_HIDE`
- `OnSize` → `GroessenAnpassungJournalWpf` repositioniert beide
  WPF-HWNDs (auch beim Splitter-Drag, weil
  `CNavigation::OnSize` denselben Hook ruft)
- `OnDraw` und `OnUpdate` haben Frühausstieg bei `IstJournalWpfAktiv()`
- `SetzeZoomfaktor` ruft `ECT_JournalSetzeZoom`
- Im Plugin-Modus (`pPluginWnd`) sind Zoom-Knopf, Zoom-Menü und
  Strg+'+'/'-' ausgegraut (Frühausstieg am Anfang von
  `CEasyCashView::OnCmdMsg`) -- ActiveX-Plugins haben keinen Zoom-Kanal.

### ECTViews — Stammdaten-Verwaltung (komplett, Stand 2026-07-07)
- `StammdatenVerwaltenView` ersetzt `CIconAuswahlBetrieb`/`CIconAuswahlBestandskonto`
  (Modus 1): Verwaltung (Neu/Löschen/Umbenennen inline/Icon/Property)
  + Filter-Auswahl ("Sel. anzeigen" liefert Index, "Alle anzeigen" = -1).
- Persistenz: `ECTEngine.StammdatenVerwaltung` hält Einträge roh
  (Suffix->Wert), schreibt die ini-Sektion komplett neu über
  `Einstellungen.SchreibeSektion` — SaldoJJJJ-Keys und unbekannte
  Suffixe überleben, Reihenfolge bleibt beim Löschen stabil (anders
  als das alte Verschieben des letzten Eintrags in die Lücke).
- Exports: `ECT_ZeigeBetriebeVerwaltenDialog(hwnd)` /
  `ECT_ZeigeBestandskontenVerwaltenDialog(nJahr, hwnd)`; Aufrufer in
  `OnViewJournalBetrieb`/`OnViewJournalBestandskonto` (USE_ECTENGINE),
  danach liest `UpdateBetriebeMenu`/`UpdateBestandskontenMenu` die
  ini neu ein (Bridge schreibt synchron).
- W-IdNr-Prüfung nach `WIdNrPruefung.cs` extrahiert (geteilt von
  FinanzamtPage + UnternehmensartView).
- **Mandanten (Stand 2026-07-08)**: dritte VM-Subklasse, aber ANDERE
  Persistenz — Mandanten liegen im App-Profil (theApp/Registry), nicht
  in der easyct.ini. Listen-Roundtrip über
  `ECT_ZeigeMandantenVerwaltenDialog` (Liste rein, geänderte Liste über
  Out-Puffer zurück); `OnFileMandanten` (mainfrm.cpp) schreibt sie IMMER
  zurück (auch bei Abbrechen) und wechselt nur bei Index >= 0.
  Datenverzeichnis-Picker = WinForms FolderBrowserDialog. Erstanlauf:
  `ECT_ZeigeMandantIconAuswahlDialog`.
- **Moduswechsel beim Löschen (Stand 2026-07-15)**: Wird der VORLETZTE
  Mandant gelöscht (Liste danach = 1), meldet der Dialog vorab, dass das
  Löschen des letzten Mandanten in den Nicht-Mandanten-Modus zurückführt.
  Wird der LETZTE Mandant gelöscht (Liste danach = 0), meldet der Dialog
  den Moduswechsel und schließt sich; sein Datenverzeichnis wird über
  `MandantenVerwaltenErgebnis.NichtMandantenModusDatenverzeichnis` +
  neuen Out-Puffer (`ECT_ZeigeMandantenVerwaltenDialog`) zurückgereicht.
  Der native Aufrufer (`OnFileMandanten`; im Startup-Pfad `WaehleMandantWpf`
  mit Rückgabe -2) setzt es als `Allgemein\Datenverzeichnis`, ruft
  `SetMandant(-1)` + `SetIniFileName` und lädt die letzte Datei. Die
  Meldungslogik sitzt in `StammdatenVerwaltenViewModel.NachLoeschen`
  (virtuell; nur Mandanten überschreiben sie).

### ECTViews — Dauerbuchungen (komplett, Stand 2026-07-08)
- `DauerbuchungenView` (modal, ersetzt den modeless `DauerbuchungenDlg`):
  Liste + Editor mit Zustandsmodell wie das Original (Liste gesperrt
  während Bearbeitung; "ausgeführt bis" nur beim Ändern editierbar).
  Presets/Konten/MwSt (vat1..4)/Betriebe/Bestandskonten kommen aus dem
  Einstellungs-Cache der Engine.
- `DauerbuchungenAusfuehrenView` fragt nur Monat/Jahr ab — die
  **Ausführung bleibt nativ** in `CEasyCashView::DauerbuchungenAusfuehren`
  (Platzhalter inkl. $+m/$--M/$#, Buchungsjahr-Rückfrage,
  Journal-Selektion). Engine-`ResolvePlatzhalter` kennt nur die
  Basis-Platzhalter.
- Exports: `ECT_ZeigeDauerbuchungenDialog` (Sync beide Richtungen +
  SetModifiedFlag bei Änderung), `ECT_ZeigeDauerbuchungenAusfuehrenDialog`.
- MwSt-Skala beachten: Engine-"Promille" = Prozent x1000 (19 % = 19000).

### Buchungsgruppen (Phasen A+B fertig, Stand 2026-07-09)
- Generalisierung des Privat-Splits: mehrzeilige Presets
  ([Buchungsposten]-Slot + `NNZ<k><Feld>`-Keys, `NNBasisBetrag`-Formel)
  erzeugen mehrere per UUID verknüpfte Buchungen (Erweiterungs-Keys
  `Buchungsgruppe`/`BuchungsgruppeRolle`/`BuchungsgruppeVorlage`;
  Alt-Split-Keys werden lesend weiter erkannt).
- Engine: `FormelParser.cs` (Arithmetik + Interpolation, KEIN
  C#-Scripting — geteilte Vorlagen dürfen keinen Code ausführen),
  `Buchungsgruppen.cs` (`BuchungsgruppenRechner`), Tests in
  ECTEngine.Tests.
- UI: `BuchungViewModel.Gruppen.cs` (partial) + Zeilen-Bereich in
  BuchungView (seit 2026-11 reine Vorschau, siehe "Erweiterbarer
  Buchen-Dialog"); Ergebnis des
  Buchen-Dialogs ist jetzt eine LISTE (`ErgebnisBuchungen`,
  `GebuchtUndWeiter` liefert Listen; ECT_ShowBuchungDialog fügt alle ein).
- **Gruppen-Bearbeitung**: Bearbeiten eines Gruppenmitglieds öffnet die
  Basis mit kompletter Gruppe (`ZeigeBuchungBearbeitenKombiDialog`);
  Speichern ersetzt die Zusatz-Buchungen unter gleicher UUID
  (`ECTBridge_BearbeiteBuchung` in ViewExports.cpp). Fallback
  Einzel-Bearbeitung bei Alt-Split/fehlender Vorlage. Kopieren entfernt
  Gruppen-Keys (`Buchung.EntferneGruppe`). Bearbeiten erhält seit dem
  Phase-A-Bugfix Erweiterungen + AfaGenauigkeit des Originals.
- **Phase C fertig (2026-07-09)**: Zeilen-Editor auf der PresetsPage
  (Live-Formelprüfung; Zeilen ohne Konto werden nicht gespeichert),
  einmaliger [Privat-Split]-Import beim Cache-Laden (Marker-Key
  `[Buchungsposten]PrivatSplitImportiert`, Formel-Variable `$mwstsatz`),
  XML-Export/Import über `PresetXml.cs` (*.ectvorlage.xml, reine Daten).
- **Phase D fertig (2026-07-12)**: Gruppen-Mitglieder tragen im Journal
  ein dezentes "[G]"-Präfix in der Beschreibungsspalte (Tooltip mit
  Rolle); Klick auf ein Mitglied markiert die ganze Gruppe als Block
  (Ctrl/Shift-Klick erlaubt weiter Einzelauswahl innerhalb der Gruppe;
  die Einzel-Kommandos Ändern/Kopieren/AfA-Abgang akzeptieren deshalb
  auch eine komplett selektierte Gruppe als "eine" Selektion und wirken
  auf die Primärzeile bzw. via Kombi-Dialog auf die Basis). Kontextmenü
  "Buchungsgruppe löschen" löscht alle Mitglieder (ein Sync, ein
  SetModifiedFlag). Beim Löschen einzelner Mitglieder fragt die geteilte
  Bridge-Funktion `ECTBridge_LoescheBuchungenMitGruppenAbfrage`
  (`BuchungenLoeschenShared.h`, Definition in JournalExports.cpp, genutzt
  von beiden JournalEventHandlern) per Ja/Nein/Abbrechen, ob die ganze
  Gruppe gelöscht werden soll (Kaskadenlöschen).
- **"Umwandeln in" (2026-08-21)**: Eine bestehende Buchung wird nachträglich
  zur Buchungsgruppe -- entweder über das Journal-Kontextmenü (Submenü
  "Umwandeln in" mit den mehrzeiligen Vorlagen der passenden Buchungsart,
  gefüllt in `JournalView.OnKontextmenueOeffnet` ->
  `JournalViewModel.AktualisiereUmwandelVorlagen`) oder im Bearbeiten-Dialog
  über das Vorlagen-Dropdown des Beschreibungsfelds (dort mit
  Sicherheitsabfrage, `BestaetigeGruppenWechsel`: umwandeln / auf andere
  Vorlage umstellen / Gruppe auflösen). Beide Wege laufen über denselben
  Bearbeiten-Dialog (`ECT_ShowBuchungUmwandelnDialog` ->
  `ZeigeBuchungBearbeitenKombiDialog(..., umwandelVorlagenSlot)` ->
  `VorgewaehltesPreset`), die Zusatz-Buchungen entstehen erst beim Speichern.
  Konto/MWSt/AfA kommen aus der Vorlage. **Beschreibung beim Bearbeiten**
  (`ECTEngine.VorlagenBeschreibung`, Tests `VorlagenBeschreibungTests`):
  beginnt der Text mit einem Vorlagennamen (längster gewinnt, nur an
  Wortgrenze), wird nur dieser Anfang getauscht, der Rest bleibt
  ("Einnahme Eigenverbrauch 3Q/2026" -> "Finanzamtsrückzahlung 3Q/2026");
  ein frei getippter Text bleibt erhalten -- er ist der Inhalt der Buchung
  und speist als `$B` die Zeilen-Templates -- und bekommt bei einer
  GRUPPEN-Vorlage deren Namen **vorangestellt** ("Reverse Charge
  EU-Eingangsrechnung: Hotel Berlin"); Präfixe stapeln sich nicht, weil der
  alte Gruppenname selbst als Vorlagen-Anfang getauscht wird. Geschützt ist
  dabei NUR die beim Öffnen geladene Beschreibung (bzw. das Ergebnis der
  letzten Vorlagen-Wahl, `_geschuetzteBeschreibung`); alles im Dialog
  Getippte ist Suchbegriff der Liste und wird komplett ersetzt -- ebenso
  bei einer NEUEN Buchung.
- **Vorschlagsliste per Tastatur**: Pfeil ab/F4 öffnet (gefiltert, ohne
  Treffer alle), Pfeile markieren, Enter übernimmt, Escape schließt; der
  Fokus bleibt im Beschreibungsfeld. Die ListBox hat bewusst KEINE
  SelectedItem-Bindung (die lud bei jeder Markierung sofort die Vorlage);
  übernommen wird im Code-Behind per Enter oder Mausdruck. Das Popup
  schließt bei Fensterwechsel, Verschieben und Klick außerhalb (Topmost-
  Fenster, folgt dem Dialog sonst nicht).

### Erweiterbarer Buchen-Dialog: Zusatz-Felder + Original-Feld-Regeln (Stand 2026-11-12)
Eine Buchungsvorlage kann den Buchen-Dialog erweitern. Benutzer-Doku:
`ECTViews/Hilfe/Buchungsvorlagen.md` (im Vorlagen-Editor über "Anleitung...").
- **Zusatz-Felder** (`PresetFeld`, max. 12 pro Vorlage): benannte
  Eingabefelder mit Platzhalter (`$anteil2`), Bezeichnung, Typ, Ziel-Box,
  Vorbelegung, Pflicht, "letzten Wert merken". Typen: betrag, zahl,
  prozent, mwst, text, auswahl, janein, konto, betrieb, bestandskonto,
  datum. Der Wert fließt als Variable in DIESELBEN Formeln/Templates wie
  `$brutto`/`$rest` (`FormelParser.ZahlVariablen/TextVariablen(..., felder)`).
  Reservierte Namen + Regeln: `VorlagenFelder.PruefeName` (mind. 2 Zeichen
  wegen der einbuchstabigen Datums-Platzhalter).
- **Original-Feld-Regeln** (`OriginalFeldRegel`): Betrag, MWSt, Beleg,
  Konto, Bestandskonto, Betrieb, AfA lassen sich pro Vorlage sperren,
  ausblenden, umbenennen. Beschreibung nur umbenennbar (trägt die
  Vorlagen-Auswahl), Datum gar nicht. Gesperrt/ausgeblendet = Wert kommt
  aus der Vorlage; für den Betrag ist das `EingabeBetragFormel` (rechnet nur
  mit Zusatz-Feldern + `$vat1..4`, Ergebnis = `$brutto` der Vorlage).
- **Basis-Templates**: `BasisTextTemplate`/`BasisBelegTemplate` formen
  Beschreibung/Beleg der Basis-Buchung (Vorschauzeile "Wird gebucht als:");
  `BasisBestandskonto`/`BasisBetrieb` wählen beim Laden vor. Alles zusammen
  = `VorlagenErweiterung` an `Preset.Erweiterung` (nie null).
- **"Aktive Vorlage"**: `Preset.IstErweitert` (Zusatz-Zeilen ODER irgendeine
  Erweiterung ODER BasisBetragFormel) -- nur solche Vorlagen bleiben bis zum
  Buchen im Dialog aktiv (`_aktiveVorlage` in BuchungViewModel.Gruppen.cs),
  auch OHNE Zusatz-Zeilen. Klassische Presets belegen weiter nur vor.
- **Manuelle Zeilen-Eingabe ist ENTFALLEN** (früher: leere Betrags-Formel/
  leerer MwSt-Ausdruck = Eingabefeld im Zeilen-Bereich). Jetzt: Zeile ohne
  Betrags-Formel wird übersprungen, leere MwSt = Satz der Basis,
  `Darstellung` ohne Wirkung (wird nur durchgereicht). Der Zeilen-Bereich im
  Dialog ist reine Vorschau. Was eine Vorlage abfragen will, deklariert sie
  als Zusatz-Feld.
- **Null-Zeilen werden nicht gebucht** (`GruppenZeile.Uebersprungen`):
  Betrag 0 nach Rundung oder keine Formel. Die Gruppen-ROLLE bleibt der
  Vorlagen-Zeilenindex, auch wenn davor Zeilen entfallen. Bleibt keine Zeile
  übrig, entsteht eine Einzelbuchung OHNE Gruppen-Keys. Fehler
  übersprungener Zeilen blockieren nicht.
- **Basis darf nicht aufgezehrt werden**: mit BasisBetragFormel blockiert
  ein Basis-Betrag von 0 bzw. mit gekipptem Vorzeichen das Buchen
  (`PruefeBasisBetrag`).
- **Feste Vorlagen-Kennung** (`Preset.Id`, ini `NNId`, GUID): vergibt
  `SpeicherePreset` (eigene > die des Platzes > neue; geleerter Platz
  verliert sie), erweiterte Vorlagen ohne Kennung bekommen sie beim Laden.
  Die Buchung merkt sie als `VorlageId`; `Einstellungen.FindeVorlagenSlot`
  findet die Vorlage darüber auch umbenannt oder umnummeriert (gemerkter
  Platz zuerst, sonst alle). Buchungen ohne Kennung: allein der Platz (der
  frühere Namensvergleich ist entfallen -- Umbenennen brach sonst den
  Bezug). Nicht im XML: eine importierte Vorlage ist eine neue.
- **Bearbeiten-Roundtrip** (`Buchung.SetzeVorlagenBezug`): die Basis-Buchung
  merkt in der Erweiterung (Namensraum "EasyCash") `BuchungsgruppeVorlage`
  (Platz; Name historisch, gilt auch für Einzelbuchungen), `VorlageId`, `VorlageName`,
  `VorlageFeld_<name>` und -- nur wo die Vorlage sie umformt --
  `VorlageEingabeBetrag/-Text/-Beleg`. Werte mit '|' werden prozent-kodiert
  (`VorlagenFelder.Kodiere`, das Pipe-Format verträgt kein '|').
  `ViewHost.ZeigeBuchungBearbeitenKombiDialog` öffnet MIT Vorlage, wenn
  `FindeVorlagenSlot` sie noch findet (`IstVorlageDerBuchung`),
  auch für Einzelbuchungen; sonst Einzel-Bearbeitung mit Hinweis
  (`VorlagenHinweis`). Die Zusatz-Buchungen werden NICHT zurückgelesen,
  sondern beim Speichern neu berechnet. `EntferneGruppe` räumt den
  Vorlagen-Bezug mit ab (Kopieren).
- **Persistenz ini** ([Buchungsposten], Platz NN): `NNF<k>Name/Bez/Typ/Box/
  Vorgabe/Pflicht/Merken/Optionen`, `NNO<Feld>` + `NNO<Feld>Bez`,
  `NNEingabeBetrag`, `NNBasisText/-Beleg/-Bestandskonto/-Betrieb`,
  `NNWert_<name>` (gemerkter letzter Wert). Die Erweiterungs-Keys werden nur
  bei Änderung geschrieben (`SpeichereWennGeaendert`) -- der Editor speichert
  bei jeder Feldänderung die ganze Vorlage.
- **XML**: Format-Version 2, sobald eine Vorlage den Dialog erweitert (sonst
  weiter 1, damit ältere Stände sie lesen). Unbekannte Typen/Boxen/
  Original-Felder werden tolerant gelesen, ungültige Platzhalter abgelehnt.
- **Dialog**: je Box ein `ItemsControl` (`FelderBetrag`, `FelderBeschreibung`,
  ...) mit `ZusatzFeldTemplateSelector` -- KEIN im Code-Behind gebautes UI.
  Original-Felder binden an `OriginalFeldZustand` (`FeldBetrag.Sichtbar/
  .Aktiv/.Beschriftung`). Fehler AUSGEBLENDETER Felder sammelt
  `VersteckteFehlerText` über den Knöpfen (sonst bliebe "Buchen" scheinbar
  grundlos wirkungslos). Gescheiterter Buchen-Versuch
  (`AbgelehnteBuchenVersuche` im VM, Reaktion in BuchungView.xaml.cs):
  Fokus auf das Eingabefeld des obersten Fehlertexts (erstes Eingabe-
  Element im kleinsten Container, höchstens bis zur GroupBox) und Feld +
  Fehlertext ins Bild rollen (`TransformToVisual`, der Fehlertext ist
  Geschwister des Felds); ab dem zweiten Versuch blinken alle Fehlertexte
  dreimal und bleiben fett (DP `BuchungView.FehlerFett`, DataTrigger im
  `ErrorStyle` über `AncestorType=local:BuchungView`, weil der Stil auch in
  Templates mit anderem DataContext steckt).
- **Summenzeile** der Vorlagen-Box: kein "Basis/Zusatz", sondern
  zusammengefasst nach dem ersten Merkmal, in dem sich die entstehenden
  Buchungen unterscheiden (Betrieb, Bestandskonto, Konto, Steuersatz;
  "Je Betrieb: Laden 70,00 Ausgabe; Werkstatt 30,00 Ausgabe" -- Semikolon
  wegen der Kommas in den Beträgen), nie über
  Richtungen addiert. Der Hinweis auf ergebnisneutrale '/'-Konten steht
  stattdessen in der Konto-Auswahl des Editors.
- **Scrollbereich**: Boxen in einem ScrollViewer, Knöpfe fest darunter.
  `SizeToContent=Height`, `MaxHeight` = Arbeitsbereich des Monitors
  (Code-Behind, per `Screen.FromHandle` + `VisualTreeHelper.GetDpi` -- NICHT
  `PresentationSource.FromVisual`, das verbietet der
  DialogBesitzer-Konventionstest); wächst das Fenster über den unteren Rand,
  rutscht es nach oben. Mausrad über einer inneren Liste am Anschlag rollt
  den äußeren Bereich weiter.
- **Editor** (PresetsPage): Abschnitte Kopf, Prüfhinweise (gelber Kasten,
  `VorlagenFelder.Pruefe` -- gespeichert wird trotzdem), "Felder des
  Buchen-Dialogs" (bewusst als Erstes), "Werte der Vorlage", "Zusatz-Felder",
  "Buchungsgruppe", Notiz. Im Dialog ausgeblendete NICHT-Pflichtfelder
  (Beleg, AfA) verschwinden auch im Editor und werden dabei neutralisiert;
  Pflichtfelder bleiben mit Vermerk stehen.
- **Konto-Auswahl im Editor** (Vorlage + Zusatz-Zeilen): editierbare
  ComboBox (`KontoAuswahlEintrag`, `TextSearch.TextPath="Wert"`) mit
  Abschnitten Platzhalter (`$konto`, Zusatz-Felder Typ Konto; nur Zeilen),
  Konten der Buchungsart (bei Zeilen die der ZEILE) und "Über
  Formularfelder": `ECTEngine/KontoVorschlaege.cs` -- Spezifikationen für
  einzeilige Fälle, die neben der EÜR eine UVA/U30-Kennzahl brauchen
  (Ausfuhr 43/011, i.g. Lieferung 41/017, §18b 21, nicht steuerbar 45,
  steuerfrei o. VSt 48, AT Grundstücke 019, PV 0 % 87, EUSt 62/061,
  steuerfreier i.g. Erwerb 91/071), gefiltert nach Land. Geprüft gegen die
  echten .ecf in `VorlagenBibliothekFelderTests`. FALLE: Fällt der gewählte
  Eintrag beim Listenwechsel weg, LEERT die editierbare ComboBox ihr
  Textfeld -- darum nach jeder neuen ItemsSource `Konto` neu melden.
  In der U30 2026 ist 1020 nur noch Summenfeld (= 1019 + 1016).
- **Hilfe**: `ECTViews/Hilfe/` -- `MarkdownDokument` (kleiner Markdown-nach-
  FlowDocument-Umsetzer), `HilfeFenster` (Inhaltsverzeichnis, Suche über
  FlowDocumentReader), Anleitungen als eingebettete `*.md`. Das Fenster hat
  bewusst KEINEN Besitzer und einen Taskleisten-Eintrag (ein Owned-Window
  liegt immer über dem Hauptfenster und fehlt in Alt+Tab -- zum Nachbauen
  der Beispiele will man wechseln/andocken); erste Position mittig auf dem
  Bildschirm des Programms, danach Position+Größe+Maximiert aus dem Profil
  (`FensterPosition.Verwalte(..., mitGroesse: true)`, gemerkt auch bei
  Deactivated, weil es beim Beenden oft noch offen ist). Gespeichert wird
  die NORMALE Lage -- bei maximiertem/minimiertem Fenster aus
  `RestoreBounds`; früher wurde in diesem Fall gar nichts gespeichert. Das
  Inhaltsverzeichnis folgt dem Bildlauf: `TextPointer.GetCharacterRect`
  liefert dort Koordinaten RELATIV ZUM SICHTBAREN AUSSCHNITT, skaliert mit
  Zoom/100 (gemessen).
- **App-Profil-Delegates** (`FensterPosition.ProfilIntLesen/-Schreiben`):
  registriert `ECTBridge_RegistriereAppProfil()` (AppProfilShared.h,
  Definition in FormularExports.cpp) -- beim Einbetten von Formular UND
  Einstellungen. Ohne Registrierung merkt sich kein WPF-Fenster seine
  Position.
- **Bibliothek**: sieben Beispiel-Vorlagen mit Zusatz-Feldern (Abschnitte
  "Aufteilen einer Rechnung", "Geldverkehr", "Reise und Bewirtung"); sie sind
  zugleich die Beispiele der Anleitung und durch `BibliothekZusatzFeldTests`
  durchgerechnet.
- **Tests**: `VorlagenFelderTests.cs` (Feldwerte, Rechner, Vorlagen-Bezug,
  ini/XML-Persistenz, Definitions-Prüfung, Bibliothek).
- **Offen**: Abnahme im echten Programm (bisher nur per Offscreen-Test-Aufbau
  gerendert und durchgebucht), steuerliche Gegenprüfung der sieben
  Bibliotheks-Vorlagen, Tastatur-Durchlauf (Tab-Reihenfolge mit
  Zusatz-Feldern).

### Vorlagen-Bibliothek (mitgeliefert, Stand 2026-08-23)
- **Kuratierte Sammlung** von Buchungsvorlagen, hierarchisch + über
  Stichwortsuche eingrenzbar — ergänzend zum Datei-Import, nicht als
  Ersatz. Knopf "Bibliothek..." auf der PresetsPage neben "Importieren...".
  Der Dialog lässt den **Ziel-Platz** über ein Dropdown wählen (nur freie
  Nummern, vorbelegt mit der ersten); `ImportiereXml(xml, zielSlot)` nimmt
  ihn entgegen, `zielSlot = -1` heißt weiterhin "erster freier".
- **Als eingebettete Ressource**, NICHT als Dateien im Programmverzeichnis:
  `ECTEngine/Ressourcen/Vorlagenbibliothek.xml`. Begründung: die Bibliothek
  gehört zur Programmversion, nicht zum Datenbestand — anders als die
  .ecf-Formulare ist sie nicht nach Steuerjahr versioniert, nicht
  länderweise über `Components:` abwählbar und muss damit auch nicht
  einzeln in `easycash.iss` gepflegt werden. Kein Deployment-Pfad, der
  fehlschlagen kann (schreibgeschütztes {app}, portable Kopien, Wine).
- **Format**: verschachtelte `<Abschnitt Titel="...">`, Blätter sind
  `<Eintrag Titel="..." Stichworte="...">` mit GENAU EINEM
  `<ECTBuchungsvorlage>`-Element im PresetXml-Austauschformat. Dadurch
  kein zweiter Vorlagen-Parser: `VorlagenBibliothek` reicht das Element
  als String an `PresetXml.Importiere` weiter, die Übernahme in den
  nächsten freien Slot macht `PresetsPageViewModel.ImportiereXml` —
  derselbe Weg wie beim Datei-Import.
- **Suche**: UND-verknüpfte Wörter über Titel/Stichworte/Name/Notiz;
  `Normalisiere()` löst Umlaute und ß auf ("gemass" findet "gemäß").
  Trifft ein Abschnittstitel, bleibt sein Inhalt vollständig sichtbar.
- **Inhalt** (14 Vorlagen unter "Auslandsgeschäfte", DE + AT): Übergang der
  Steuerschuld (Deutschland §13b, Österreich §19, je inkl.
  Kleinunternehmer-Variante, dazu die für beide Länder gültige
  Ausgangsrechnung), Innergemeinschaftlicher Warenverkehr (i.g. Lieferung
  für beide Länder; Wareneinkauf getrennt nach DE 19/7 % und AT 20/10 %),
  Einfuhr aus dem Drittland (Wareneinkauf, entrichtete EUSt). Die
  Steuerbeträge laufen über neutrale `/`-Konten (siehe unten), soweit sie
  sich mit dem Vorsteuerabzug aufheben.
- **Zwei Regeln bestimmen die Gliederung** (stehen auch im Katalog-Kopf):
  1. Ein Konto kann nur Felder EINER Richtung tragen — `ErmittleFeldInfo`
     bricht sonst mit "E/A gemischt" ab. Ein Steuerbetrag, der zugleich
     den Aufwand erhöhen und in einer Einnahmen-Kennzahl erscheinen muss
     (Kleinunternehmer), braucht deshalb ZWEI Zeilen.
  2. DE und AT passen nur dort in eine Vorlage, wo Zeilenzahl UND
     Buchungsrichtung übereinstimmen. Beim Übergang der Steuerschuld ist
     das nicht so (DE: Steuer als Einnahmen-KZ 47/85, AT: als
     Ausgaben-KZ 1057), und die österreichische U30 rechnet die
     Erwerbsteuer selbst aus (2072 = 1072x20/100, Vorsteuer 1065 als
     Summenfeld) — Zusatzzeilen wären dort doppelt gezählt. Diese Fälle
     stehen in Länder-Unterabschnitten, alles andere trägt de- UND
     at-Block in einer Vorlage.
- **Tests**: `VorlagenBibliothekTests` prüft Struktur, Suche und dass jede
  Vorlage über `PresetXml.Importiere` lesbar ist;
  `VorlagenBibliothekFelderTests` prüft die Spezifikationen gegen die
  ECHTEN .ecf des Repos (Feld existiert, ist bebuchbar statt Summenfeld,
  Richtung einheitlich und passend zur Buchungsart). Der reine
  Syntax-Test allein hätte das E/A-Mischen nicht bemerkt.

### Neutrale Konten ('/'-Präfix)
Konten, deren Name mit `/` beginnt, speisen ihre verknüpften
Formularfelder ganz normal, bleiben aber aus Gewinn und EÜR heraus:
`EinnahmenSumme`/`AusgabenSumme` (easycashdoc.cpp) überspringen sie,
`EuerBericht` nimmt nur den MwSt-Anteil ("(nur UST)"/"(nur VST)"),
`UstErklaerungBericht` überspringt sie — der `FormularRechner` kennt die
Regel bewusst NICHT. Genau daraus entsteht die Neutralität: die
Voranmeldung wird gefüttert, der Gewinn nicht berührt.

### Ad-hoc-Kontoselektor / HoleKontoMitFeldern (Stand 2026-07-15)
- Konto-Feld einer Vorlagen-Zeile (und Basis-Konto eines Presets) kann
  statt eines Kontonamens eine **Feld-Spezifikation** tragen:
  `$de:E/Ü-Rechnung=1103|Umsatzsteuer-Voranmeldung=48||at:Beilage E1a=9040|Umsatzsteuer=1020||`
  ('$' + Land-Blöcke mit "||" getrennt, Kürzel de/at/ch nach
  `[Persoenliche_Daten]land` 0/1/2; pro Block `Formularname=Feld-Id`-Paare
  mit '|' getrennt, UND-Kombination; aufgelöst wird das ERSTBESTE Konto
  in Slot-Reihenfolge, Einnahmen vor Ausgaben). Erkennungs-Heuristik:
  `$` + zwei Buchstaben + `:` (kollidiert nicht mit Template-Variablen).
- **Meta-Paar `$name=<Kontoname>`** (2026-08-23): Vorschlag für den
  Anlage-Dialog statt der aneinandergehängten Feldnamen, pro Land-Block
  einer. Formularnamen beginnen nie mit '$', darum kollisionsfrei;
  unbekannte `$`-Schlüssel werden ÜBERSPRUNGEN statt abgelehnt, damit
  eine ältere Binary (V3-Plugin) eine neuere Spezifikation nicht gegen
  ein Phantom-Formular verknüpft.
- Engine: `KontoFeldSelektor.cs` (Parse/LoeseAuf/FindeKonto rein lesend —
  läuft live in `BuchungsgruppenRechner.Berechne`; `ErmittleFeldInfo`
  liest Feldnamen + E/A-Typ aus den .ecf via EUKonten; `ErzeugeKonto`
  persistiert über die EUKonten-Mechanik). Tests: KontoFeldSelektorTests.
- UI: fehlt das Konto, öffnet beim LADEN der Vorlage `KontoAnlegenView`
  (nur Kontoname einzugeben, vorbelegt mit den Feldnamen " / "-getrennt);
  Abbruch lässt den Zeilen-Fehler stehen und blockiert das Buchen.
  Verdrahtung über `BuchungViewModel.KontoAnlegenAbfrage` (Callback aus
  dem BuchungView-Code-Behind). Der PresetsPage-Zeilen-Editor prüft die
  Spezifikation live auf Syntaxfehler.
- Plugin-API: `HoleKontoMitFeldern(LPCSTR spez)` — V4 in
  `ECTBridge/KontoExports.cpp` (managed über `ViewHost.HoleKontoMitFeldern`),
  V3 nativ in `ECTIFace/ectifacemisc.cpp` (auf master implementiert,
  Commit 41b144b, hierher gemergt; eigener MFC-Dialog IDD_KONTO_ANLEGEN).
  Rückgabe: Kontoname oder "" (Abbruch, Spezifikations-Fehler oder alle
  100 Slots belegt — Fehler als MessageBox). Beide Welten müssen sich
  identisch verhalten (Plugin-Kompatibilität V3/V4).

### WYSIWYG-Druck + Formlos-Berichte (komplett, Stand 2026-07-19)
- **Prinzip**: Gedruckt wird exakt die aktuelle Ansicht mit den aktiven
  Ribbon-Filtern. Der alte `DruckauswahlDlg` (Parallel-Filterwelt
  `m_*FilterPrinter` + tagesgenauer von/bis-Bereich) ist im
  USE_ECTENGINE-Pfad abgeklemmt; tagesgenauer Zeitraum entfällt
  ersatzlos. `.ecf`-Formulardruck läuft inzwischen ebenfalls über WPF
  (`FormularDruckBauer`, siehe Abschnitt Formular-Modi).
- **Druck-Infrastruktur** (`ECTViews/Druck/`): `DruckDokument` baut aus
  `DruckBlock`-Listen ein A4-FixedDocument (Kopfzeile Titel+Filter+Datum,
  Seitennummern, Keep-with-next für Abschnittstitel, Spaltenkopf-
  Wiederholung nach Seitenumbruch). Journal: `JournalDruckBauer` rendert
  die JournalRow-Listen des ViewModels mit fester Druckschrift 10
  (zoom-unabhängig; Spaltenlayout wie am Bildschirm, Icon-Spalten nur
  wenn belegt). Seitenansicht = `DruckVorschauFenster` (DocumentViewer).
- **Formlos-Ribbon-Split-Button** ("Formlos\l", Ansicht-Panel, Default =
  Freestyle-EÜR; Menü `IDR_ANSICHT_FORMLOS`): vier Berichte als ANSICHT
  (Vollflächen-Overlay wie die Einstellungen, `ZeigeBerichtWpf(typ)` /
  `VerstecktBerichtWpf` in easycashview.cpp; Moduswechsel Journal/
  Formular/Plugin/Einstellungen räumen den Bericht ab). Engine-Logik
  decimal-basiert + getestet: `EuerBericht` (Port von DrawEURechungToDC),
  `UstErklaerungBericht` (Port von DrawUmStErklaerungToDC inkl.
  Elster-Vorauszahlungen), `KontenplanBericht` (neu, aus `EUKonten`),
  Modell `Berichte.cs` (`Bericht`/`BerichtZeile`/`BerichtZeitraum`).
- **Verdrahtung**: Strg+P im WPF-Journal/Bericht → Callback →
  `OnFilePrint2` (ein Einstiegspunkt, Wine-Guard
  `DruckenUnterWineGesperrt()`); `ID_FILE_PRINT`-Accelerator im
  USE_ECTENGINE-Pfad auf `OnFilePrint2`; Filter-Änderungen →
  `AktualisiereJournalFilter` → auch `ECT_BerichtAktualisiere`;
  Zoom → `ECT_BerichtSetzeZoom`. Buchen-Handler-Guards um
  `IstBerichtWpfAktiv()` erweitert.
- **Plugin-Druck**: `DruckePlugin(bVorschau)` (easycashview.cpp) —
  COM-Kaskade im Plugin-Modus: IE-`ExecWB` (HTML-Plugins, auch
  Seitenansicht) → `IOleCommandTarget` → `IPrint` → Fenster-Abbild
  per `WM_PRINT`+`PRF_CHILDREN` auf Bitmap, gestreckt auf Drucker-DC
  (Einseiten-Fallback; `IViewObject2::Draw` zeichnet bei
  fensterbasierten MFC-Controls wie ECTElster/Fahrtenbuch die
  Kindfenster NICHT — leere Seite — und ist nur noch Reserve für
  fensterlose Controls). Plugins
  laufen in-process, HDC-Übergabe wäre daher auch für eine spätere
  kooperative Plugin-Methode (`DruckeSeite(hdc, n)`) möglich.

### Formular-Modi (WPF, komplett, Stand 2026-07-20)
- **Ablöse von DrawFormularToDC**: Das native Formular-System ist
  datengetrieben (generischer Interpreter über .ecf-Feldtypen), darum
  deckt EIN Renderer + EIN Rechner alle Formulare ab.
- **Engine**: `FormularDefinition.cs` (Vollparser: Geometrie in
  Promille 0-1000/0-1414, Seitenbilder, Abschnitte; CP1252-Fallback;
  Mutations-API + XMLite-formatgetreues Speichern — Byte-Roundtrip
  getestet, native Leser/ELSTER lesen die Dateien weiter),
  `FormularRechner.cs` (exakter long/Cent-Port von
  GetFormularwertByIndex, ECTBridge/easycashdoc.cpp:2259: Einnahmen/
  Ausgaben/Summe/Einstellungsdaten/Dokumentdaten/Freitext,
  Summe-Formelparser mit Rekursion+Zyklenschutz, Zeitraum aus
  voranmeldungszeitraum-Attribut, Betriebsfilter mit C-Präzedenz,
  AfA-Regeln). Die native Rechenfunktion bleibt UNANGETASTET — sie
  versorgt das ELSTER-Plugin; Divergenz-Wächter ist
  `ECT_FormularVergleichsdump` (läuft im Debug-Build bei jedem
  Formular-Öffnen, Diff pro Feld in den Debug-Output).
- **Geometrie/WYSIWYG**: `FormularLayout` ist die EINZIGE
  Umrechnungsklasse für Ansicht UND Druck (x = h/1000·B,
  y = v/1414·H − H/136; Referenz = nativer DRUCK-Pfad mit VCHARS=68;
  die Bildschirm-Querformat-Näherung querformat_faktor=2 wurde bewusst
  nicht nachgebaut). Font: `FontDip` mit Kalibrierkonstante
  (ReferenzCharHeightPx=16, GdiZelleZuEm=1.17) — nativ hing die
  Schriftgröße von der Journal-Bildschirmschrift ab (Quirk); bei
  Abweichungen im Sichttest NUR diese Konstanten justieren.
- **Ansicht**: Vollflächen-Overlay (Muster Formlos): `ZeigeFormularWpf`/
  `VerstecktFormularWpf` in easycashview.cpp; `m_GewaehltesFormular`
  bleibt gepflegt (Menü-Häkchen, UVA-Autowahl nativ, ELSTER).
  OnCmdMsg-Zweige (ID_FORMULAR_BASE+i, ID_ANSICHT_FORMULARE) rufen
  ZeigeFormularWpf; Formular-zu-Formular-Wechsel läuft ohne
  Re-Embedding (ECT_FormularWechsle). Einstellungen über Formular
  öffnen/schließen stellt die Formular-Ansicht wieder her
  (VerstecktEinstellungenWpf(bFormularWiederherstellen)). Zoom
  geometrisch per ScaleTransform (Prozentwert wie m_zoomfaktor,
  eigener ECT_FormularSetzeZoom-Kanal).
- **Designer** (ersetzt m_bFormularfelderAnzeigen + CFormularfeld):
  Kontextmenü der FormularView ("Felder anzeigen/bearbeiten", Feld
  bearbeiten/löschen/neu, Abschnitt neu, Feldwert kopieren, Datei im
  Editor). Drag mit Live-Vorschau (RenderTransform), Strg-Klick =
  Mehrfachauswahl, Pfeiltasten = 1-Promille-Feinjustage (Shift: 10);
  Speichern sofort in die .ecf. Abschnitte auch über Rechtsklick in
  der Seitenleiste editierbar.
- **USt-Vorauszahlungen**: `UstVorauszahlungenView` (ersetzt
  CUstVorauszahlungenDlg; Zeiträume 1-12/41-44), Engine-Helfer
  `UstVorauszahlungen.cs` (Doc-ErweiterungStore "Elster"/
  "Dauerfristverlängerung", Normalisierung wie nativ), Export
  `ECT_ZeigeUstVorauszahlungenDialog`; UstErklaerungBericht liest
  über denselben Helfer.
- **Offen**: Sicht-/Druckabnahme (Font-Kalibrierung), Vergleichsdump
  auf echten Mandantendaten, Moduswechsel-Matrix (siehe TODO
  Test-Checkliste).

### Demo-Modus (Stand 2026-11-24, nur v4)
Start mit `/demo` (oder `-demo`), aus dem Ribbon (Optionen --> Programm -->
"Demo", mit Rückfrage; im Demo-Modus "Demo beenden") oder aus den
Startoptionen. Neustart = reguläres Beenden (mit den normalen
Speichern-Rückfragen) + `ShellExecute` in `CEasyCashApp::ExitInstance`
(`NeustartNachBeenden`, `m_nNeustart`).
- **Sandkasten statt Einzelsperren**: echte Nutzerdaten dürfen unter keinen
  Umständen berührt werden. Darum (1) frisches Datenverzeichnis
  `%TEMP%\EasyCT-Demo\<PID>-<Zeit>` mit Markierungsdatei, ini per
  `FileMode.CreateNew` -- jeder übersehene ini-Schreibzugriff landet dort;
  gelöscht in `ExitInstance`, verwaiste Ordner beim nächsten Demo-Start
  (`ECTBridge/DemoModus.cpp`). (2) Eigener Registry-Zweig "<Profil> Demo"
  (`WechsleInsDemoProfil`, VOR jedem Profil-Zugriff; die Altdaten-Übernahme
  aus C:\Windows\easyct.ini entfällt), wird beim Start geleert und NACH
  `CWinAppEx::ExitInstance` gelöscht (die Basisklasse schreibt sonst die
  MRU-Liste neu hinein). Nur der Registrierschlüssel wird lesend übernommen.
  (3) Sperren mit Rückfrage "Im Demo-Modus ist diese Funktion nicht erlaubt.
  Demo-Modus beenden?" (`ECT_DemoFunktionGesperrt`).
- **Sperren**: Kommandos in `CMainFrame::OnCommand` (NICHT nur OnCmdMsg:
  `CMDIFrameWnd::OnCommand` reicht WM_COMMAND zuerst ans aktive
  Dokumentfenster, dort behandelt das Dokument ID_FILE_SAVE selbst) --
  Liste `IstImDemoModusGesperrt` (Neu/Öffnen/Speichern/MRU/Jahreswechsel/
  Datensicherung/Mandanten/Datenverzeichnis/Registrierungsinfo). Jedes neue
  oder geöffnete Dokument (auch Drag&Drop, DDE, Plugins) läuft durch
  `CMyMultiDocTemplate::OpenDocumentFile` -- genau EIN Dokument ist erlaubt.
  Stille Verteidigung dahinter: `CDocument::DoSave` (VOR dem Datei-Dialog --
  ein gescheitertes "Speichern unter" löscht sonst die gewählte Datei!),
  `CEasyCashDocBridge::OnSaveDocument`/`SaveModified`,
  `OnWiederherstellungsdateiSave`, `Serialize` beim Speichern (wirft),
  Formular-Designer (`FormularDefinition.SpeichereAls` prüft
  `DemoModus.Aktiv`). Export/Druck bleiben erlaubt (Ziel wählt der Nutzer).
  Plugins laufen; die Steuernummer 99/999/99999 ist absichtlich ungültig.
- **Daten**: `ECTEngine/Ressourcen/Demo/easyct.ini` (Platzhalter
  `{JAHR}`/`{VORJAHR}`) + `Demodaten.xml` (Sammeldatei, s.u., für 2025
  geschrieben, `DemoModus.VerschiebeJahr` verschiebt Datum, Jahreszahlen in
  Texten/Belegen und die "UST-Zahlbetrag-JJJJ-NN"-Schlüssel). Demojahr =
  ältester gemeinsamer Stand der installierten EÜR-, UVA- und
  USt-Erklärungsformulare (`DemoModus.ErmittleJahr`; alte Erklärungen
  heißen intern "Umsatzsteuer-Voranmeldung" und zählen nicht). Persona
  Franziska Federkiel (Illustration + "Druckladen", Tintenfeld), ~150 Buchungen,
  4 Dauerbuchungen, AfA (fortgeführt + neu), GWG, 7/19 %, §13b, §18b,
  Drittland, Bewirtung, Privatanteil, Umbuchungen, Vorauszahlungen.
  **Neu erzeugen**: `ECTEngine/Ressourcen/Demo/Demodaten-erzeugen.ps1`
  (Windows PowerShell 5.1, braucht gebaute ECTEngine.dll; rechnet die
  Buchungsgruppen mit dem echten BuchungsgruppenRechner und übernimmt die
  Vorlagen 10-17 aus der Bibliothek mit festen Kennungen; Datei muss UTF-8
  MIT BOM bleiben, sonst liest PS 5.1 die Umlaute im C#-Teil falsch).
- **Dokument ohne "Neu"-Dialog**: `CEasyCashDocBridge::OnNewDocument`
  Demo-Zweig --> `ECT_DemoDokumentFuellen` (`BuchungsDocument.UebernimmVon`
  + `SyncManagedToNative`).
- **Tests**: `DemoModusTests` (Feldverknüpfungen gegen die echten .ecf des
  Demojahrs, USt-Abgleich ohne Befund, Konten/Betriebe/Bestandskonten der
  ini, Gruppen mit ihrer Vorlage reproduzierbar, Bestandskonten nie im
  Minus, Jahresverschiebung).
- **Ribbon-Bild**: Index 7 in `RES/toolbar_einstellungen_32/16.bmp` (32bpp,
  Alpha NICHT vormultipliziert).

### XML-Speicherformat (Stand 2026-11-24, noch nicht im UI)
Parallel zum CArchive-.eca-Format, Ziel: ohne C++/MFC, GoBD/DSGVO-tauglich
(eine Datei je Buchung, mit GoBDify hash- und zeitstempelbar).
- `ECTEngine/Speicherformat/BuchungsdateiXml.cs`: Elemente `<Buchung>`,
  `<Dauerbuchung>`, `<Dokument>` + Sammeldatei `<ECTBuchungsdatei Format="1">`.
  Bytegenau reproduzierbar (Invariant-Kultur, feste Attributreihenfolge,
  Erweiterungen sortiert, UTF-8 ohne BOM, LF). Die `Uuid` einer Buchung ist
  hier DAUERHAFT (in .eca transient).
- `ECTEngine/Speicherformat/BuchungsOrdner.cs`: `kopf/kopf-NNNNNN.xml`,
  `buchungen/<id>-NNNNNN.xml`; nur Änderungen werden neue Versionen,
  Löschen = Löschvermerk, nie überschreiben (Temp-Datei + `File.Move`),
  jede Version trägt den SHA-256 ihrer Vorgängerin; `Pruefe()` findet Lücken
  und Manipulationen. Tests: `BuchungsdateiXmlTests`/`BuchungsOrdnerTests`.

### Persistenz
- `NavigationBreitenverhaeltnis` (Promille) wird vom existierenden
  `CExtSplitter`/`CChildFrame::OnSize` automatisch gehalten — kein
  Extra-Code nötig.

## Test-Daten
- 372 Buchungen, 4 Dauerbuchungen (typische Testdatei)

## Wichtige Code-Wegweiser im Original

```
easycashview.cpp:
  273-310    OnInitialUpdate, SetupScroll
  1051-1267  Navigations-Befüllungs-Block (USE_ECTENGINE skippt das)
  1482-1545  OnSize + SetupScroll
  1577-...   OnDraw (USE_ECTENGINE: weißer Hintergrund + return)
  2415       DrawToDC_Datum (Vorlage für JournalViewModel.BaueAnzeigeNachDatum)
  2706       DrawToDC_Konten
  3145       DrawToDC_Bestandskonten
  3457       DrawToDC_Anlagenverzeichnis
  9497ff     ActiveX-Plugin-Embedding (Vorlage für HwndSource-Embedding)
  9928       SetzeZoomfaktor

childfrm.cpp:
  118-122    Splitter-Setup (ViewWnd/NavigationWnd-Verknüpfung)
  178+       OnSize mit NavigationBreitenverhaeltnis-Persistenz

extsplitter.cpp:
  395        WriteProfileInt für NavigationBreitenverhaeltnis

navigation.cpp:                — alte CListCtrl-Navigation, im
                                 USE_ECTENGINE-Modus per SW_HIDE
                                 verdeckt durch WPF-Navigation

buchendlg.cpp:                 — Original-MFC-Buchungsdialog
                                 (durch BuchungView ersetzt im
                                 USE_ECTENGINE-Pfad)
```

## Konvention für ECTBridge-Patches

Wenn ich Änderungen an `easycashview.cpp` etc. liefere, ist der Code
im Patch immer **vollständig im `#ifdef USE_ECTENGINE`-Block**
gekapselt. Der alte MFC-Render-Pfad bleibt unverändert daneben
existieren und kann durch Wegnehmen des Switches reaktiviert werden.

**USE_ECTIFACE wird nur noch gekapselt, nicht mehr gebaut (Entscheidung
Thomas, 2026-11-17):** v3 lebt als echter `master`, der zweite Build im
Branch wird nicht mehr gepflegt oder getestet. Gekapselt wird trotzdem
weiter, weil der alte Code dann wörtlich im `#else` steht und der Diff zu
master klein bleibt -- Merges aus master laufen so ohne Konflikte an den
umgebauten Stellen. Also: alten Code nicht löschen und im `#else` nicht
umbauen, sondern stehen lassen; neuen Code nur im `USE_ECTENGINE`-Zweig.
Ein `#else`-Zweig, der nicht mehr kompiliert, ist kein Fehler, den es zu
beheben gilt (Klammerbalance je Zweig trotzdem nicht zerstören).

**Ausnahme**: Beim Refactoring der Einstellungs-Architektur (siehe unten)
ist `USE_ECTENGINE` explizit nicht zu beachten — der Cache wird global,
und ein paralleler alter Pfad würde nur Inkonsistenzen schaffen.

## Globaler Einstellungs-Cache (Plugin-API-kompatibel)

Statt der alten Pro-Dokument-Verwaltung (`einstellungen1..5` als
`CPropertyPage`-Member in jeder `CEasyCashView`) gibt es jetzt einen
**globalen Key-Value-Cache** in `ECTEngine::Einstellungen`:

```
ECTEngine/Einstellungen.cs           — Static Dictionary, WertGeaendert-Event
ECTBridge/EinstellungenExports.h     — Native C-API
ECTBridge/EinstellungenExports.cpp   — C++/CLI-Bridge, ini-I/O
```

### Lifecycle
- App-Start: `SetIniFileName()` (in `ECTBridge/ectifacemisc.cpp`) ruft
  jetzt automatisch `ECT_LadeEinstellungen()` → Cache wird komplett
  aus easyct.ini befüllt.
- Mandantenwechsel: Selbiges, da `OnFileMandanten` / `OnFileWaehleDatenverzeichnis`
  in `mainfrm.cpp` `SetIniFileName()` aufrufen.
- Settings-Dialog OK: `SaveProfile()` ruft am Ende `ECT_LadeEinstellungen()`
  → andere offene MDI-Dokumente sehen die Änderung sofort.
- `ECT_SpeichereEinstellung()` schreibt synchron in die ini.

### Schlüsselformat (wie Plugin-API)
- Kurzform: `"fname"` → Sektion `Finanzamt`, Ini-Key `name`
            (Auflösung via `IniSektion()` aus `ectifacemisc.cpp`).
- Explizit: `"[Sektion]Key"`.
- **Variante X**: Cache-Key = exakt was der Aufrufer übergibt.
  Konvention: immer Kurzform verwenden (so wie Plugin-Interface).

### Zugriff aus nativem Code
```cpp
#include "ECTBridge\EinstellungenExports.h"
int g = ECT_HoleEinstellungInt("AbschreibungGenauigkeit", 0);
ECT_SpeichereEinstellung("fname", "Finanzamt Musterstadt");
```

### Stand der Migration
- Infrastruktur: ✅ fertig
- Bulk-Replacement von `einstellungen[1-5]->m_xxx`: nur an einer
  repräsentativen Stelle demonstriert (`buchendlg.cpp:1100`),
  Rest siehe TODO.md.
- Arrays (`EinnahmenRechnungsposten` etc.): explizit ausgenommen,
  später separater Plan.

## Offene Punkte

Siehe `TODO.md`.

**USt-Abgleich Voranmeldung/Erklärung (Stand 2026-11-16, portiert, Abnahme offen):**
Seit dem Merge 4a2360b heißt die Umsatzsteuererklärung 2025/2026 intern
`Umsatzsteuererklärung` und braucht eigene Kontenzuweisungen. Der Abgleich
hält beide Zuweisungen zusammen; Datenmodell und Regeln sind mit v3
(`UStAbgleich*.cpp/.h`) identisch, beide lesen dieselbe easyct.ini. Vor jeder
Arbeit daran `UST-ABGLEICH.md` lesen (Datenmodell, Regeln, Entscheidungen,
Abnahme-Schritte). In v4:
- Engine: `ECTEngine/UstAbgleich.cs` (1:1-Port von `CUStAbgleich`, arbeitet
  auf `EUKonto.Feldzuweisungen`; `FuerJahr()` merkt je Jahr), Tests
  `UstAbgleichTests` (alle Fälle des v3-Testrahmens gegen die echten .ecf).
  `KontoFeldSelektor.ErzeugeKonto` führt die Erklärung eindeutig still mit.
- Konten-Seite: roter Anschluss (`AnschlussZustand.UstUnstimmig`) in der
  Spalte, die der Befund verfälscht, Befund im Tooltip, Kopfzeile mit
  "Abgleichen..."; `WeiseFeldZu` führt das Gegenstück mit (still, Rückfrage
  oder Feldauswahl als Kontextmenü). Jahr = Variante der Spalte
  "Umsatzsteuererklärung".
- Dialog: `ECTViews/UstAbgleich/` (`UstAbgleichView` + ViewModel), von der
  Konten-Seite und über die CaptionBar (`ECT_ZeigeUstAbgleichDialog`).
- Hinweis am Formular: native CaptionBar wie v3, aber Text/Zählung managed
  (`ECT_UstAbgleichMeldung` im `USE_ECTENGINE`-Zweig von
  `CEasyCashView::UStAbgleichMeldung`).
- **FALLE `SaveProfile()` im WPF-Pfad**: Die nativen `einstellungen1..5`
  werden in v4 nur beim Öffnen der Ansicht geladen (`LoadProfile`), die
  WPF-Einstellungen schreiben am Cache vorbei an ihnen. `SaveProfile()`
  schreibt aber das GANZE Profil aus diesen Kopien zurück und überschreibt
  damit alles, was seitdem in den WPF-Einstellungen geändert wurde. Darum
  ruft `OnUStAbgleich` in v4 kein `SaveProfile()` mehr (der WPF-Dialog
  speichert selbst). Die übrigen Aufrufer sind im v4-Pfad harmlos (direkt
  nach `LoadProfile()`: `OnInitialUpdate`, `LoadProfile` selbst) oder nur
  im `#else`-Zweig bzw. im alten `buchendlg.cpp` erreichbar. Neue Aufrufer
  im WPF-Pfad nicht einführen.
