using System;
using System.Threading.Tasks;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Controls.Primitives;
using System.Windows.Input;
using System.Windows.Threading;
using ECTViews.ViewModels;

namespace ECTViews.Views
{
    public partial class BuchungView : Window
    {
        // Timer, der den Notiz-Balloon nach ein paar Sekunden wieder schliesst.
        private readonly DispatcherTimer _notizTimer;

        public BuchungView()
        {
            InitializeComponent();

            _notizTimer = new DispatcherTimer
            {
                Interval = TimeSpan.FromSeconds(6)
            };
            _notizTimer.Tick += (s, e) =>
            {
                _notizTimer.Stop();
                NotizBalloon.IsOpen = false;
            };

            // Balloon schliessen, wenn das Fenster geschlossen wird.
            Closed += (s, e) => { _notizTimer.Stop(); NotizBalloon.IsOpen = false; };

            // Alt-Kuerzel der Icon-Listen (siehe OnFensterPreviewKeyDown).
            PreviewKeyDown += OnFensterPreviewKeyDown;
            PreviewKeyUp += OnFensterPreviewKeyUp;
            Deactivated += (s, e) => VersteckeAltHinweise();
            Deactivated += (s, e) => SchliessePopups();
            // Verschiebt der ANWENDER das Fenster, gehen die Popups zu (sie
            // folgen dem Fenster nicht). Rueckt das Fenster dagegen selbst
            // nach oben, weil es gewachsen ist, bleiben sie -- siehe
            // HalteImArbeitsbereich.
            LocationChanged += (s, e) => { if (!_rueckeSelbst) SchliessePopups(); };
            PreviewMouseDown += OnFensterPreviewMouseDown;

            // Fensterhoehe an den Arbeitsbereich binden (siehe unten).
            SourceInitialized += (s, e) => BegrenzeAufArbeitsbereich();
            Loaded += (s, e) => BegrenzeAufArbeitsbereich();
            LocationChanged += (s, e) => BegrenzeAufArbeitsbereich();
            SizeChanged += (s, e) => HalteImArbeitsbereich();
        }

        // ----------------------------------------------------------
        // Fensterhoehe und Scrollbereich
        //
        // Der Dialog passt seine Hoehe dem Inhalt an (SizeToContent=Height):
        // laedt der Anwender eine Buchungsvorlage mit Zusatz-Feldern, waechst
        // das Fenster. Zwei Dinge fehlen WPF dabei von Haus aus:
        //   - eine Obergrenze: ohne MaxHeight wuechse das Fenster ueber den
        //     Bildschirm hinaus, statt den Scrollbalken zu zeigen;
        //   - das Nachruecken: das Fenster waechst nach UNTEN. Steht es
        //     schon tief, muss es nach oben rutschen, damit die Knoepfe am
        //     unteren Rand sichtbar bleiben.
        // Hat der Anwender die Hoehe von Hand gezogen, schaltet WPF
        // SizeToContent ab -- dann bleibt die Groesse, und der Scrollbalken
        // uebernimmt.
        // ----------------------------------------------------------

        /// <summary>Arbeitsbereich (ohne Taskleiste) des Monitors, auf dem
        /// das Fenster steht, in WPF-Einheiten.</summary>
        private Rect Arbeitsbereich()
        {
            var hwnd = new System.Windows.Interop.WindowInteropHelper(this).Handle;
            if (hwnd == IntPtr.Zero)
                return SystemParameters.WorkArea;   // Fenster noch nicht erzeugt

            // Screen liefert Geraete-Pixel, WPF rechnet in 1/96 Zoll.
            var px = System.Windows.Forms.Screen.FromHandle(hwnd).WorkingArea;
            var dpi = System.Windows.Media.VisualTreeHelper.GetDpi(this);
            return new Rect(
                new Point(px.Left / dpi.DpiScaleX, px.Top / dpi.DpiScaleY),
                new Point(px.Right / dpi.DpiScaleX, px.Bottom / dpi.DpiScaleY));
        }

        private void BegrenzeAufArbeitsbereich()
        {
            double hoehe = Arbeitsbereich().Height;
            if (hoehe > MinHeight && Math.Abs(MaxHeight - hoehe) > 0.5)
                MaxHeight = hoehe;
        }

        // True, solange das Fenster sich selbst verschiebt (nicht der Anwender).
        private bool _rueckeSelbst;

        private void HalteImArbeitsbereich()
        {
            if (WindowState != WindowState.Normal || double.IsNaN(Top)) return;
            var bereich = Arbeitsbereich();
            if (Top + ActualHeight <= bereich.Bottom) return;

            _rueckeSelbst = true;
            try { Top = Math.Max(bereich.Top, bereich.Bottom - ActualHeight); }
            finally { _rueckeSelbst = false; }

            // Typischer Ausloeser ist das Laden einer Vorlage mit
            // Zusatz-Feldern -- genau dann erscheint auch ihre Notiz. Den
            // Balloon an der neuen Fensterposition neu aufbauen statt ihn
            // (wie beim Verschieben von Hand) zu schliessen.
            if (NotizBalloon.IsOpen)
            {
                NotizBalloon.IsOpen = false;
                NotizBalloon.IsOpen = true;
            }
        }

        /// <summary>Beim Scrollen blieben Vorlagen-Liste und Notiz-Balloon an
        /// ihrer alten Bildschirmposition stehen (Popups folgen ihrem
        /// Bezugselement nicht) -- also schliessen.
        /// ScrollChanged ist ein bubbelndes Routed Event: auch das Rollen
        /// INNERER Listen kommt hier an -- insbesondere das der Vorlagen-Liste
        /// selbst (WPF leitet Ereignisse aus dem Popup ueber dessen logischen
        /// Elternbaum weiter). Ohne die Pruefung auf FelderScroll schloss
        /// jedes Rollen in der Liste (Mausrad, Bildlaufleiste, Pfeil ab ueber
        /// den sichtbaren Bereich hinaus) die Liste sofort wieder.</summary>
        private void OnFelderScrollChanged(object sender, ScrollChangedEventArgs e)
        {
            if (!ReferenceEquals(e.OriginalSource, FelderScroll)) return;
            if (Math.Abs(e.VerticalChange) > 0.5)
                SchliessePopups();
        }

        /// <summary>
        /// Mausrad ueber einer der inneren Listen (Bestandskonto, Betrieb,
        /// Zusatz-Feld-Listen): eine WPF-Liste verschluckt das Mausrad auch
        /// dann, wenn sie selbst schon am Anschlag steht -- der Dialog liesse
        /// sich mit dem Zeiger ueber einer Liste nicht weiterrollen. Darum
        /// rollt hier der aeussere Scrollbereich, sobald die innere Liste in
        /// der gewuenschten Richtung nichts mehr zu rollen hat.
        /// </summary>
        private void OnFelderPreviewMouseWheel(object sender, MouseWheelEventArgs e)
        {
            // Innersten Scrollbereich zwischen Mauszeiger und FelderScroll
            // suchen. Kommt das Ereignis aus einem Popup (Vorlagen-Liste),
            // endet der visuelle Baum vorher -- dann nicht eingreifen.
            ScrollViewer innen = null;
            var element = e.OriginalSource as DependencyObject;
            while (element != null && !ReferenceEquals(element, FelderScroll))
            {
                if (innen == null && element is ScrollViewer sv) innen = sv;
                element = element is System.Windows.Media.Visual
                       || element is System.Windows.Media.Media3D.Visual3D
                    ? System.Windows.Media.VisualTreeHelper.GetParent(element)
                    : LogicalTreeHelper.GetParent(element);
            }
            if (element == null || innen == null) return;

            bool innenKannRollen = e.Delta > 0
                ? innen.VerticalOffset > 0
                : innen.VerticalOffset < innen.ScrollableHeight;
            if (innenKannRollen) return;

            FelderScroll.ScrollToVerticalOffset(FelderScroll.VerticalOffset - e.Delta / 3.0);
            e.Handled = true;
        }

        /// <summary>Schliesst Vorlagen-Liste und Notiz-Balloon.</summary>
        private void SchliessePopups()
        {
            if (DataContext is BuchungViewModel vm)
                vm.VorschlaegeOffen = false;
            _notizTimer.Stop();
            NotizBalloon.IsOpen = false;
        }

        /// <summary>
        /// Schliesst die Vorlagen-Liste bei jedem Mausklick ausserhalb von
        /// Beschreibungsfeld, Dropdown-Knopf und der Liste selbst. Klicks IN
        /// der Liste kommen hier ebenfalls an (WPF leitet Routed Events aus
        /// einem Popup ueber dessen logischen Elternbaum weiter) und muessen
        /// deshalb ausgenommen werden; der Dropdown-Knopf schaltet selbst um.
        /// </summary>
        private void OnFensterPreviewMouseDown(object sender, MouseButtonEventArgs e)
        {
            if (!(DataContext is BuchungViewModel vm) || !vm.VorschlaegeOffen) return;
            var quelle = e.OriginalSource as DependencyObject;
            if (IstInnerhalb(quelle, VorschlagPopup.Child)
                || IstInnerhalb(quelle, BeschreibungBox)
                || IstInnerhalb(quelle, VorschlaegeKnopf))
                return;
            vm.VorschlaegeOffen = false;
        }

        /// <summary>True, wenn <paramref name="element"/> gleich
        /// <paramref name="vorfahr"/> ist oder darunter liegt (visueller Baum,
        /// fuer Inhaltselemente wie Run ueber den logischen Baum).</summary>
        private static bool IstInnerhalb(DependencyObject element, DependencyObject vorfahr)
        {
            if (vorfahr == null) return false;
            while (element != null)
            {
                if (ReferenceEquals(element, vorfahr)) return true;
                element = element is System.Windows.Media.Visual
                       || element is System.Windows.Media.Media3D.Visual3D
                    ? System.Windows.Media.VisualTreeHelper.GetParent(element)
                    : LogicalTreeHelper.GetParent(element);
            }
            return false;
        }

        public BuchungView(BuchungViewModel viewModel) : this()
        {
            DataContext = viewModel;
            viewModel.RequestClose += () => Close();
            viewModel.PresetNotizAnzeigen += ZeigeNotizBalloon;
            viewModel.RequestFokus += OnRequestFokus;
            // B/K-Kurzwahl im Belegfeld: weiter zur Konto-Auswahl (wie v3).
            // Verzoegert, damit die Bindung den ersetzten Text erst noch ins
            // Feld zurueckschreibt.
            viewModel.RequestKontoFokus += () => Dispatcher.BeginInvoke(
                new Action(() => { if (KontoBox.IsVisible && KontoBox.IsEnabled) KontoBox.Focus(); }),
                DispatcherPriority.Background);
            viewModel.PropertyChanged += (s, e) =>
            {
                if (e.PropertyName == nameof(BuchungViewModel.AbgelehnteBuchenVersuche))
                    OnBuchenAbgelehnt(viewModel.AbgelehnteBuchenVersuche);
            };

            // Ad-hoc-Kontoselektor: fehlt das per Feld-Spezifikation
            // ("$de:Formular=Id|...||") geforderte Konto, fragt der
            // Anlage-Dialog nach dem Kontonamen.
            viewModel.KontoAnlegenAbfrage = (bedarf, nameVorschlag) =>
                Stammdaten.KontoAnlegenView.ZeigeDialog(bedarf, owner: this,
                    nameVorschlag: nameVorschlag);

            // DSGVO-Einwilligung vor der ersten Online-Kursabfrage.
            viewModel.ApiEinwilligungAbfrage = WaehrungApiEinwilligung.Sicherstellen;

            // Sicherheitsabfrage, wenn die Wahl einer Vorlage im Bearbeiten-
            // Modus die Buchung in eine Buchungsgruppe umwandelt, eine Gruppe
            // umstellt oder auflöst.
            viewModel.UmwandlungBestaetigen = (text, titel) =>
                MessageBox.Show(this, text, titel,
                    MessageBoxButton.YesNo, MessageBoxImage.Question)
                == MessageBoxResult.Yes;
            viewModel.UmwandlungHinweis = (text, titel) =>
                MessageBox.Show(this, text, titel,
                    MessageBoxButton.OK, MessageBoxImage.Information);

            // Auch beim erstmaligen Oeffnen die "Weiterbuchen-Verhalten"-
            // Einstellung zum Cursor beachten (nur bei neuer Buchung, nicht
            // beim Bearbeiten/Kopieren).
            Loaded += OnInitialFokus;

            // Ueber das Ribbon-Dropdown vorgewaehlte Buchungsvorlage laden --
            // erst wenn das Fenster steht, damit ein evtl. noetiger
            // "Konto anlegen"-Dialog einen sichtbaren Owner hat.
            Loaded += OnVorwahlLaden;
        }

        /// <summary>Laedt eine ueber das Ribbon-Dropdown vorgewaehlte Vorlage,
        /// sobald das Fenster geladen ist (siehe
        /// <see cref="BuchungViewModel.VorgewaehltesPreset"/>).</summary>
        private void OnVorwahlLaden(object sender, RoutedEventArgs e)
        {
            Loaded -= OnVorwahlLaden;   // nur einmal
            if (DataContext is BuchungViewModel vm)
                vm.LadeVorgewaehlteVorlage();
        }

        /// <summary>Setzt beim Oeffnen des Dialogs den Anfangsfokus gemaess der
        /// Einstellung "Tagesdatum einfügen und Cursor ins Betragsfeld": ins
        /// Betrag- oder sonst ins Tag-Feld -- aber nur bei einer neuen Buchung.</summary>
        private void OnInitialFokus(object sender, RoutedEventArgs e)
        {
            Loaded -= OnInitialFokus;   // nur einmal
            if (DataContext is BuchungViewModel vm && vm.WeiterbuchenSichtbar)
                OnRequestFokus(vm.CursorInsBetragsfeld);
        }

        /// <summary>Setzt nach "Weiterbuchen" den Fokus: auf das Betrag-Feld
        /// (Einstellung "Tagesdatum einfügen und Cursor ins Betragsfeld") oder
        /// sonst auf das Tag-Feld. Verzoegert, damit das Re-Init der Maske
        /// abgeschlossen ist, bevor der Fokus gesetzt wird.</summary>
        private void OnRequestFokus(bool aufBetrag)
        {
            Dispatcher.BeginInvoke(new Action(() =>
            {
                var box = aufBetrag ? BetragBox : TagBox;
                box.Focus();
                box.SelectAll();
            }), DispatcherPriority.Background);
        }

        // ------------------------------------------------------------------
        // Abgelehnter Buchen-Versuch: Fokus auf das erste Feld mit Fehler,
        // ab dem zweiten Versuch blinken die Fehlertexte (normal/fett).
        // ------------------------------------------------------------------

        public static readonly DependencyProperty FehlerFettProperty =
            DependencyProperty.Register(nameof(FehlerFett), typeof(bool), typeof(BuchungView),
                new PropertyMetadata(false));

        /// <summary>Fehlertexte fett (ErrorStyle bindet daran).</summary>
        public bool FehlerFett
        {
            get => (bool)GetValue(FehlerFettProperty);
            set => SetValue(FehlerFettProperty, value);
        }

        private DispatcherTimer _blinkTimer;
        private int _blinkSchritte;

        private void OnBuchenAbgelehnt(int versuche)
        {
            if (versuche <= 0)
            {
                // frische Maske (Weiterbuchen): wieder normal
                _blinkTimer?.Stop();
                FehlerFett = false;
                return;
            }

            // Erst nach dem Layout-Durchgang: die Fehlertexte sind eben
            // erst sichtbar geworden.
            Dispatcher.BeginInvoke(new Action(FokussiereErstenFehler),
                DispatcherPriority.Loaded);

            // Beim ersten Mal reicht der rote Text. Danach dreimal fett
            // aufblinken und fett stehen bleiben -- sonst wirkt der Klick
            // wie verschluckt, wenn der Fehler schon zu sehen war.
            if (versuche >= 2) StarteBlinken();
        }

        private void StarteBlinken()
        {
            if (_blinkTimer == null)
            {
                _blinkTimer = new DispatcherTimer(DispatcherPriority.Normal, Dispatcher)
                {
                    Interval = TimeSpan.FromMilliseconds(180)
                };
                _blinkTimer.Tick += (s, e) =>
                {
                    // Schritte 1..5: fett, normal, fett, normal, fett
                    _blinkSchritte++;
                    FehlerFett = _blinkSchritte % 2 == 1;
                    if (_blinkSchritte >= 5) _blinkTimer.Stop();
                };
            }
            _blinkTimer.Stop();
            _blinkSchritte = 0;
            FehlerFett = false;
            _blinkTimer.Start();
        }

        /// <summary>
        /// Setzt den Fokus auf das Eingabefeld des obersten sichtbaren
        /// Fehlertexts und rollt Feld und Fehlertext ins Bild. Fehlertexte
        /// stehen im Dialog immer UNTER ihrem Feld (in derselben Box bzw.
        /// demselben Zusatz-Feld-Template); gesucht wird darum das erste
        /// Eingabe-Element im nächsten umschließenden Container. Ohne
        /// eigenes Feld (Fehler der Vorschau-Zeilen, der Gruppe, versteckter
        /// Felder) wird nur der Text ins Bild gerollt.
        /// </summary>
        private void FokussiereErstenFehler()
        {
            var stil = TryFindResource("ErrorStyle") as Style;
            if (stil == null || !(Content is FrameworkElement wurzel)) return;

            TextBlock erster = null;
            double ersterY = double.MaxValue;
            foreach (var tb in AlleImBaum<TextBlock>(wurzel))
            {
                if (tb.Style != stil || !tb.IsVisible || string.IsNullOrEmpty(tb.Text)) continue;
                double y;
                try { y = tb.TransformToAncestor(wurzel).Transform(new Point(0, 0)).Y; }
                catch (InvalidOperationException) { continue; }
                // Fehler außerhalb des Scrollbereichs (ausgeblendete Felder)
                // nur, wenn es sonst keinen gibt
                if (!IstImScrollbereich(tb)) y += 1e6;
                if (y < ersterY) { ersterY = y; erster = tb; }
            }
            if (erster == null) return;

            var feld = EingabeFuerFehler(erster);
            if (feld != null)
            {
                feld.Focus();
                // Feld UND Fehlertext darunter ins Bild
                try
                {
                    // Fehlertext ist Geschwister, kein Kind des Felds
                    var unten = erster.TransformToVisual(feld)
                        .Transform(new Point(0, erster.ActualHeight)).Y;
                    feld.BringIntoView(new Rect(0, 0, feld.ActualWidth,
                        Math.Max(feld.ActualHeight, unten)));
                }
                catch (InvalidOperationException) { feld.BringIntoView(); }
            }
            else
                erster.BringIntoView();
        }

        private bool IstImScrollbereich(DependencyObject d)
        {
            for (; d != null; d = System.Windows.Media.VisualTreeHelper.GetParent(d))
                if (ReferenceEquals(d, FelderScroll)) return true;
            return false;
        }

        /// <summary>Erstes bedienbares Eingabe-Element im kleinsten
        /// umschließenden Container des Fehlertexts; höchstens bis zur
        /// GroupBox (darüber gehörte es zu einer anderen Box).</summary>
        private static FrameworkElement EingabeFuerFehler(TextBlock fehler)
        {
            DependencyObject d = System.Windows.Media.VisualTreeHelper.GetParent(fehler);
            for (int tiefe = 0; d != null && tiefe < 12; tiefe++)
            {
                if (d is FrameworkElement container)
                {
                    foreach (var kandidat in AlleImBaum<FrameworkElement>(container))
                    {
                        bool eingabe = kandidat is TextBoxBase
                            || kandidat is ComboBox || kandidat is ListBox
                            || kandidat is CheckBox;
                        // Teile einer ComboBox (ihr Editierfeld) nicht einzeln
                        if (eingabe && kandidat is TextBoxBase
                            && kandidat.TemplatedParent is ComboBox) continue;
                        if (eingabe && kandidat.IsVisible && kandidat.IsEnabled
                            && kandidat.Focusable)
                            return kandidat;
                    }
                }
                if (d is GroupBox || d is ScrollViewer) break;
                d = System.Windows.Media.VisualTreeHelper.GetParent(d);
            }
            return null;
        }

        private static System.Collections.Generic.IEnumerable<T> AlleImBaum<T>(DependencyObject d)
            where T : DependencyObject
        {
            if (d is T t) yield return t;
            int n = System.Windows.Media.VisualTreeHelper.GetChildrenCount(d);
            for (int i = 0; i < n; i++)
                foreach (var x in AlleImBaum<T>(System.Windows.Media.VisualTreeHelper.GetChild(d, i)))
                    yield return x;
        }

        /// <summary>Selektiert beim Fokus-Erhalt den vorhandenen Feldinhalt
        /// (Datum, Betrag, Beschreibung, Beleg), damit Tippen ihn direkt
        /// ersetzt. Greift nur bei nicht-leerem Feld.</summary>
        private void OnFeldGotKeyboardFocus(object sender, KeyboardFocusChangedEventArgs e)
        {
            if (sender is TextBox box && box.Text.Length > 0)
                box.SelectAll();
        }

        /// <summary>Sorgt dafuer, dass die Vorselektion auch beim Fokussieren
        /// per Mausklick greift: der erste Klick setzt nur den Fokus (WPF
        /// wuerde sonst sofort den Cursor platzieren und die Selektion
        /// aufheben); ein weiterer Klick positioniert dann normal.</summary>
        private void OnFeldPreviewMouseLeftButtonDown(object sender, MouseButtonEventArgs e)
        {
            if (sender is TextBox box && !box.IsKeyboardFocusWithin)
            {
                box.Focus();
                e.Handled = true;
            }
        }

        // ----------------------------------------------------------
        // Alt-Kuerzel fuer die Icon-Listen
        //
        // Alt+1..Alt+9 und Alt+0 waehlen die ersten ZEHN Bestandskonten,
        // Strg+Alt+<Ziffer> die ersten zehn Betriebe (Pendant zu
        // IDC_ALT1..IDC_ALT6 im MFC-Original, dort als kleine Knoepfe unter
        // den Listen). Solange Alt gedrueckt ist, zeigen die Listeneintraege
        // ihr Kuerzel.
        //
        // Alt kommt in WPF nicht als normaler Tastendruck herein: e.Key ist
        // dann Key.System, die eigentliche Taste steht in e.SystemKey.
        // ----------------------------------------------------------

        /// <summary>Die tatsaechlich gedrueckte Taste -- bei gehaltenem Alt
        /// liefert WPF Key.System und die echte Taste in SystemKey.</summary>
        private static Key EchteTaste(KeyEventArgs e)
        {
            return e.Key == Key.System ? e.SystemKey : e.Key;
        }

        /// <summary>Ziffer 0-9 der Taste, sonst -1 (nur die Zifferreihe --
        /// der Ziffernblock bleibt frei fuer Alt+Zahlencode-Eingaben).</summary>
        private static int ZifferAus(Key taste)
        {
            if (taste >= Key.D0 && taste <= Key.D9) return taste - Key.D0;
            return -1;
        }

        /// <summary>
        /// True, wenn die gedrueckte Strg+Alt-Kombination in Wahrheit AltGr
        /// ist. Windows meldet AltGr als linkes Strg PLUS rechtes Alt -- ohne
        /// diese Unterscheidung wuerde die deutsche Tastatur ihre AltGr-Zeichen
        /// verlieren (AltGr+8 = '[', AltGr+7 = '{', AltGr+3 = '³' ...), weil
        /// wir sie als Betriebs-Kuerzel wegfangen.
        /// </summary>
        private static bool IstAltGr()
        {
            return Keyboard.IsKeyDown(Key.RightAlt);
        }

        private void OnFensterPreviewKeyDown(object sender, KeyEventArgs e)
        {
            if (!(DataContext is BuchungViewModel vm)) return;

            var taste = EchteTaste(e);

            if (taste == Key.LeftAlt || taste == Key.RightAlt)
            {
                vm.AltHinweiseSichtbar = true;
                return;
            }

            if ((Keyboard.Modifiers & ModifierKeys.Alt) != ModifierKeys.Alt) return;

            int ziffer = ZifferAus(taste);
            if (ziffer < 0) return;

            bool mitStrg = (Keyboard.Modifiers & ModifierKeys.Control) == ModifierKeys.Control;
            if (mitStrg && IstAltGr()) return;   // AltGr-Zeichen durchlassen

            vm.WaehleUeberHotkey(ziffer, betrieb: mitStrg);
            // Auch dann als erledigt melden, wenn die Liste den Eintrag nicht
            // hat: sonst quittiert Windows das Kuerzel mit einem Piepton.
            e.Handled = true;
        }

        private void OnFensterPreviewKeyUp(object sender, KeyEventArgs e)
        {
            var taste = EchteTaste(e);
            if (taste != Key.LeftAlt && taste != Key.RightAlt) return;

            VersteckeAltHinweise();

            // Losgelassenes Alt NICHT an DefWindowProc durchreichen: Windows
            // macht daraus SC_KEYMENU und schaltet das Fenster in den
            // Menue-Modus. Weil dieses Fenster keine Menueleiste hat, landet
            // die Auswahl auf dem SYSTEMMENUE -- unsichtbar, bis der naechste
            // Druck auf Return/Leertaste/Pfeil-ab es aufklappt. Genau das
            // passierte nach einem Blick auf die Alt-Kuerzel: das naechste
            // Return im Beschreibungsfeld oeffnete das Fenstermenue statt zu
            // buchen. Alt+Leertaste erreicht das Systemmenue weiterhin.
            e.Handled = true;
        }

        /// <summary>Blendet die Kuerzel-Schilder wieder aus. Auch noetig, wenn
        /// das Fenster mit gedruecktem Alt verlassen wird (Alt+Tab) -- das
        /// KeyUp kommt dann nie an.</summary>
        private void VersteckeAltHinweise()
        {
            if (DataContext is BuchungViewModel vm)
                vm.AltHinweiseSichtbar = false;
        }

        // ----------------------------------------------------------
        // Automatischer Feldwechsel in der Datumszeile
        //
        // Pendant zu BuchenDlg::OnChangeDatumTag/-Monat/-Jahr: sobald das Feld
        // voll getippt ist (2 Ziffern bei Tag/Monat, 4 beim Jahr) und der
        // Cursor am Ende steht, springt der Fokus ins naechste Feld. Anders als
        // im Original ist das naechste Feld nach dem Datum die BESCHREIBUNG --
        // sie steht in dieser Maske vor dem Betrag, weil die Wahl einer
        // Buchungsvorlage die MWSt. setzt.
        //
        // Wichtig: nur reagieren, wenn das Feld auch den Tastaturfokus hat.
        // Sonst wuerde ein programmatisches Befuellen der Datumsfelder
        // (SetzeFrischesDatum beim Oeffnen/Weiterbuchen) den Fokus verschieben.
        // ----------------------------------------------------------

        /// <summary>True, wenn das Feld gerade per Tastatur bis zur vollen
        /// Laenge <paramref name="laenge"/> gefuellt wurde und der Cursor ohne
        /// Selektion am Ende steht (Pendant zu GetSel(m,n) mit m==n==Laenge).</summary>
        private static bool FeldVollGetippt(object sender, int laenge)
        {
            var box = sender as TextBox;
            return box != null
                && box.IsKeyboardFocused
                && box.Text.Length == laenge
                && box.SelectionLength == 0
                && box.CaretIndex == laenge;
        }

        private void OnDatumTagTextChanged(object sender, TextChangedEventArgs e)
        {
            if (FeldVollGetippt(sender, 2))
                MonatBox.Focus();
        }

        private void OnDatumMonatTextChanged(object sender, TextChangedEventArgs e)
        {
            if (!FeldVollGetippt(sender, 2)) return;
            // Ist das Jahresfeld gesperrt, wird es uebersprungen (wie nativ).
            if (JahrBox.IsEnabled) JahrBox.Focus();
            else BeschreibungBox.Focus();
        }

        private void OnDatumJahrTextChanged(object sender, TextChangedEventArgs e)
        {
            if (FeldVollGetippt(sender, 4))
                BeschreibungBox.Focus();
        }

        /// <summary>Dropdown-Knopf neben dem Beschreibungsfeld: klappt die
        /// ungefilterte Vorlagen-Liste auf bzw. wieder zu (Pendant zum
        /// ComboBox-Pfeil des MFC-Originals). Der Knopf ist Focusable=False,
        /// darum bleibt der Fokus im Beschreibungsfeld bzw. wird dorthin
        /// gesetzt -- so schliesst das Popup wie gewohnt ueber dessen
        /// LostFocus, wenn der Anwender woanders hinklickt.</summary>
        private void OnVorschlaegeKnopf(object sender, RoutedEventArgs e)
        {
            if (!(DataContext is BuchungViewModel vm)) return;
            if (vm.VorschlaegeOffen)
            {
                vm.VorschlaegeOffen = false;
            }
            else
            {
                vm.OeffneAlleVorschlaege();
                BeschreibungBox.Focus();
            }
        }

        /// <summary>Schliesst die Vorschlagsliste, wenn das Beschreibungsfeld
        /// den Fokus verliert. Verzoegert, damit ein Klick auf einen Vorschlag
        /// noch verarbeitet wird (Selection -> Preset laden), bevor das Popup
        /// zugeht.</summary>
        private void OnBeschreibungLostFocus(object sender, RoutedEventArgs e)
        {
            Dispatcher.BeginInvoke(new Action(() =>
            {
                if (DataContext is BuchungViewModel vm)
                    vm.VorschlaegeOffen = false;
            }), DispatcherPriority.Background);
        }

        // ----------------------------------------------------------
        // Tastaturbedienung der Vorlagen-Liste (wie eine ComboBox)
        //
        // Der Fokus bleibt immer im Beschreibungsfeld; die Pfeiltasten
        // verschieben nur die Markierung in der Liste:
        //   Pfeil ab (auch Alt+Pfeil ab / F4) -- Liste oeffnen bzw. naechster
        //       Eintrag. Beim Oeffnen gefiltert nach dem Feldtext; passt
        //       nichts (z.B. beim Bearbeiten), erscheinen alle Vorlagen.
        //   Pfeil auf -- vorheriger Eintrag
        //   Enter     -- markierten Eintrag uebernehmen (ohne Markierung:
        //                normal weiter, d.h. Buchen-Knopf)
        //   Escape    -- Liste schliessen (statt den Dialog abzubrechen)
        // ----------------------------------------------------------

        private void OnBeschreibungPreviewKeyDown(object sender, KeyEventArgs e)
        {
            if (!(DataContext is BuchungViewModel vm)) return;
            var taste = EchteTaste(e);
            bool offen = vm.VorschlaegeOffen;

            switch (taste)
            {
                case Key.Down:
                case Key.F4:
                    if (!offen)
                    {
                        vm.OeffneVorschlaegeFuerTastatur();
                        if (vm.VorschlaegeOffen && taste == Key.Down)
                            MarkiereVorschlag(0);
                    }
                    else if (taste == Key.Down)
                        MarkiereVorschlag(VorschlagListe.SelectedIndex + 1);
                    else
                        vm.VorschlaegeOffen = false;   // F4 schaltet um
                    e.Handled = true;
                    break;

                case Key.Up:
                    if (!offen) return;
                    MarkiereVorschlag(Math.Max(VorschlagListe.SelectedIndex - 1, 0));
                    e.Handled = true;
                    break;

                case Key.Enter:
                    if (!offen || !(VorschlagListe.SelectedItem is BuchungViewModel.PresetVorschlag v))
                        return;
                    vm.GewaehlterVorschlag = v;
                    e.Handled = true;   // nicht zusaetzlich buchen
                    break;

                case Key.Escape:
                    if (!offen) return;
                    vm.VorschlaegeOffen = false;
                    e.Handled = true;   // Dialog NICHT abbrechen
                    break;
            }
        }

        /// <summary>Markiert den Eintrag <paramref name="index"/> (auf den
        /// gueltigen Bereich begrenzt) und rollt ihn in den sichtbaren
        /// Bereich.</summary>
        private void MarkiereVorschlag(int index)
        {
            int anzahl = VorschlagListe.Items.Count;
            if (anzahl == 0) return;
            index = Math.Max(0, Math.Min(index, anzahl - 1));
            VorschlagListe.SelectedIndex = index;
            VorschlagListe.ScrollIntoView(VorschlagListe.Items[index]);
        }

        /// <summary>Uebernimmt den angeklickten Eintrag. Schon beim
        /// Mausdruck (und als erledigt markiert), damit die ListBox weder
        /// Fokus noch Mauscapture an sich zieht. Klicks auf die Bildlaufleiste
        /// liegen auf keinem ListBoxItem und laufen normal weiter.</summary>
        private void OnVorschlagAngeklickt(object sender, MouseButtonEventArgs e)
        {
            if (!(DataContext is BuchungViewModel vm)) return;
            var element = e.OriginalSource as DependencyObject;
            while (element != null && !(element is ListBoxItem))
                element = element is System.Windows.Media.Visual
                       || element is System.Windows.Media.Media3D.Visual3D
                    ? System.Windows.Media.VisualTreeHelper.GetParent(element)
                    : LogicalTreeHelper.GetParent(element);
            if (!(element is ListBoxItem item)
                || !(item.DataContext is BuchungViewModel.PresetVorschlag v)) return;
            vm.GewaehlterVorschlag = v;
            e.Handled = true;
        }

        /// <summary>Waehrungsrechner-Knopf neben dem Betragsfeld: klappt ein
        /// Menue mit den in den Einstellungen ausgewaehlten Waehrungen auf. Die
        /// Auswahl einer Waehrung startet die (asynchrone) Kursabfrage und
        /// Umrechnung. Baut das Menue programmatisch wie das MFC-Original
        /// (OnBnClickedWaehrungsrechner), gespeist aber aus der Whitelist.</summary>
        private void OnWaehrungsrechnerKnopf(object sender, RoutedEventArgs e)
        {
            if (!(DataContext is BuchungViewModel vm)) return;
            if (!(sender is Button knopf)) return;

            var menue = new ContextMenu
            {
                PlacementTarget = knopf,
                Placement = PlacementMode.Bottom
            };

            var aktive = vm.WaehrungenFuerMenue();
            if (aktive == null || aktive.Count == 0)
            {
                menue.Items.Add(new MenuItem
                {
                    Header = "Keine Währungen ausgewählt – bitte unter "
                             + "Einstellungen › Währungsumrechnung auswählen",
                    IsEnabled = false
                });
            }
            else
            {
                foreach (var w in aktive)
                {
                    string code = w.Code;   // fuer die Closure festhalten
                    var item = new MenuItem { Header = w.Code + "  –  " + w.Name };
                    item.Click += async (s2, e2) => await UmrechnungAusfuehren(vm, code);
                    menue.Items.Add(item);
                }
            }

            menue.IsOpen = true;
        }

        /// <summary>Fuehrt die Umrechnung aus und faengt JEDEN Fehler ab, damit
        /// die Buchungsmaske nicht abstuerzt (Issue #21, Befund Darkwing371):
        /// Netz-/Server-/Eingabefehler landen in einer freundlichen Meldung,
        /// die UI bleibt waehrend des asynchronen Abrufs bedienbar.</summary>
        private async Task UmrechnungAusfuehren(BuchungViewModel vm, string code)
        {
            try
            {
                await vm.WaehrungUmrechnenAsync(code);
            }
            catch (Exception ex)
            {
                try
                {
                    MessageBox.Show(this,
                        "Die Währungsumrechnung ist nicht möglich:\n\n" + ex.Message,
                        "Währungsumrechnung",
                        MessageBoxButton.OK, MessageBoxImage.Warning);
                }
                catch { /* Fenster evtl. schon geschlossen -- ignorieren */ }
            }
        }

        /// <summary>Zeigt die Preset-Notiz als Balloon und (re)startet den
        /// Auto-Schliess-Timer.</summary>
        private void ZeigeNotizBalloon(string notiz)
        {
            if (string.IsNullOrWhiteSpace(notiz)) return;
            NotizText.Text = notiz;
            // Neu oeffnen erzwingt das Repositionieren/Fade-In.
            NotizBalloon.IsOpen = false;
            NotizBalloon.IsOpen = true;
            _notizTimer.Stop();
            _notizTimer.Start();
        }
    }
}
