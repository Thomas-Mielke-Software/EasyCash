// BuchungsDocument.cs -- Zentrales Buchungsdokument
//
// Ersetzt die Geschäftslogik aus: CEasyCashDoc : CDocument (EasyCashDoc.h/cpp)
// NICHT von CDocument abgeleitet -- die MFC-Vererbung bleibt in der Bridge.
//
// Die beiden separaten Linked Lists (CBuchung *Einnahmen, *Ausgaben) werden
// zu einer einzigen List<Buchung> zusammengeführt. Die Unterscheidung erfolgt
// über Buchung.Art.
//
// Diese Datei ist Bestandteil von EasyCash&Tax, der freien EÜR-Fibu
// Copyleft (GPLv3) 2024 Thomas Mielke

using System;
using System.Collections.Generic;
using System.Linq;

namespace ECTEngine
{
    /// <summary>
    /// Zentrales Buchungsdokument -- enthält alle Buchungen, Dauerbuchungen
    /// und die zugehörige Geschäftslogik.
    ///
    /// CEasyCashDoc-Feldmapping:
    ///
    ///   C++ Member                              --> C# Property
    ///   CBuchung *Einnahmen, *Ausgaben           --> Buchungen (List, Art-Property)
    ///   CDauerbuchung *Dauerbuchungen             --> Dauerbuchungen (List)
    ///   int Buchungszaehler                       --> Buchungszaehler
    ///   int nLaufende..FuerEinnahmen/Ausgaben     --> LaufendeBelegnr...
    ///   int nLaufende..FuerBank/Kasse             --> LaufendeBelegnr...
    ///   int nJahr                                 --> Jahr
    ///   CString csWaehrung                        --> Waehrung
    ///   CString csUrspruenglicheWaehrung          --> UrspruenglicheWaehrung
    ///   int AbschreibungGenauigkeit               --> GlobaleAfaGenauigkeit
    ///   CString Erweiterung                       --> Erweiterungen
    ///   int Version                               --> DokumentVersion
    ///   int nNachfrageIntervall                    --> BackupNachfrageIntervallTage
    ///   CTime ctNachfrageTermin                   --> BackupNachfrageTermin
    /// </summary>
    public class BuchungsDocument
    {
        // ----------------------------------------------
        // Buchungslisten (ersetzen die Linked Lists)
        // ----------------------------------------------

        /// <summary>
        /// Alle Buchungen (Einnahmen und Ausgaben in einer Liste).
        /// Im Original: zwei separate Linked Lists (Einnahmen, Ausgaben).
        /// </summary>
        public List<Buchung> Buchungen { get; } = new List<Buchung>();

        /// <summary>Alle Dauerbuchungen.</summary>
        public List<Dauerbuchung> Dauerbuchungen { get; } = new List<Dauerbuchung>();

        // ----------------------------------------------
        // Zähler und Belegnummern
        // ----------------------------------------------

        /// <summary>Gesamtzähler aller jemals erstellten Buchungen.</summary>
        public int Buchungszaehler { get; set; }

        public int LaufendeBelegnrEinnahmen { get; set; } = 1;
        public int LaufendeBelegnrAusgaben { get; set; } = 1;
        public int LaufendeBelegnrBank { get; set; } = 1;     // seit Doc-Version 8
        public int LaufendeBelegnrKasse { get; set; } = 1;    // seit Doc-Version 8

        // ----------------------------------------------
        // Dokumentmetadaten
        // ----------------------------------------------

        /// <summary>Buchungsjahr (int nJahr). Seit Version 4.</summary>
        public int Jahr { get; set; }

        /// <summary>Aktuelle Währung (CString csWaehrung). Seit Version 6.</summary>
        public string Waehrung { get; set; } = "EUR";

        /// <summary>Ursprüngliche Währung (CString csUrspruenglicheWaehrung).</summary>
        public string UrspruenglicheWaehrung { get; set; } = "";

        /// <summary>Globale AfA-Genauigkeit (int AbschreibungGenauigkeit). Seit Version 7.</summary>
        public AfaGenauigkeit GlobaleAfaGenauigkeit { get; set; } = AfaGenauigkeit.Monatsgenau;

        /// <summary>Dokumentformat-Version (aktuell 13).</summary>
        public int DokumentVersion { get; set; } = 13;

        // ----------------------------------------------
        // Konten (aus INI-Datei, nicht aus .eca)
        // Die Bridge befüllt diese aus der easyct.ini
        // ----------------------------------------------

        /// <summary>
        /// Einnahmen-Kontennamen (max. 100, aus m_csEinnahmenKonten).
        /// Werden in der Bridge aus der INI-Datei geladen.
        /// </summary>
        public string[] EinnahmenKonten { get; set; } = new string[100];

        /// <summary>Ausgaben-Kontennamen.</summary>
        public string[] AusgabenKonten { get; set; } = new string[100];

        // ----------------------------------------------
        // Erweiterungen (Dokument-Ebene)
        // ----------------------------------------------

        /// <summary>
        /// Plugin-Erweiterungsdaten auf Dokumentebene.
        /// Seit Version 7. Pipe-Format wie bei Buchungen.
        /// </summary>
        public ErweiterungStore Erweiterungen { get; set; } = new ErweiterungStore();

        // ----------------------------------------------
        // Backup-Einstellungen (seit Version 13)
        // ----------------------------------------------

        /// <summary>Backup-Nachfrage-Intervall in Tagen.</summary>
        public int BackupNachfrageIntervallTage { get; set; } = 7;

        /// <summary>Nächster Backup-Nachfrage-Termin.</summary>
        public DateTime BackupNachfrageTermin { get; set; }

        // ----------------------------------------------
        // Komfort-Zugriffe
        // ----------------------------------------------

        /// <summary>Alle Einnahmen-Buchungen.</summary>
        public IEnumerable<Buchung> Einnahmen =>
            Buchungen.Where(b => b.Art == Buchungsart.Einnahme);

        /// <summary>Alle Ausgaben-Buchungen.</summary>
        public IEnumerable<Buchung> Ausgaben =>
            Buchungen.Where(b => b.Art == Buchungsart.Ausgabe);

        // ----------------------------------------------
        // Summenberechnung
        // Reimplementiert: CEasyCashDoc::EinnahmenSumme/AusgabenSumme
        // ----------------------------------------------

        /// <summary>
        /// Brutto-Summe der Einnahmen in Cent.
        /// Reimplementiert CEasyCashDoc::EinnahmenSumme(int MonatsFilter, LPCTSTR KontoFilter).
        /// </summary>
        /// <param name="monatsFilter">0 = alle Monate, 1-12 = nur dieser Monat.</param>
        /// <param name="kontoFilter">Leer = alle Konten, sonst nur dieses Konto.</param>
        public int EinnahmenSumme(int monatsFilter = 0, string kontoFilter = "")
            => Summe(Buchungsart.Einnahme, monatsFilter, kontoFilter, brutto: true);

        /// <summary>Brutto-Summe der Ausgaben in Cent.</summary>
        public int AusgabenSumme(int monatsFilter = 0, string kontoFilter = "")
            => Summe(Buchungsart.Ausgabe, monatsFilter, kontoFilter, brutto: true);

        /// <summary>Netto-Summe der Einnahmen in Cent.</summary>
        public int EinnahmenSummeNetto(int monatsFilter = 0, string kontoFilter = "")
            => Summe(Buchungsart.Einnahme, monatsFilter, kontoFilter, brutto: false);

        /// <summary>Netto-Summe der Ausgaben in Cent.</summary>
        public int AusgabenSummeNetto(int monatsFilter = 0, string kontoFilter = "")
            => Summe(Buchungsart.Ausgabe, monatsFilter, kontoFilter, brutto: false);

        /// <summary>Saldo (Einnahmen - Ausgaben) brutto in Cent.</summary>
        public int Saldo(int monatsFilter = 0) =>
            EinnahmenSumme(monatsFilter) - AusgabenSumme(monatsFilter);

        /// <summary>Saldo netto in Cent.</summary>
        public int SaldoNetto(int monatsFilter = 0) =>
            EinnahmenSummeNetto(monatsFilter) - AusgabenSummeNetto(monatsFilter);

        private int Summe(Buchungsart art, int monatsFilter, string kontoFilter, bool brutto)
        {
            var query = Buchungen.Where(b => b.Art == art);

            if (monatsFilter > 0 && monatsFilter <= 12)
                query = query.Where(b => b.Datum.Month == monatsFilter);

            if (!string.IsNullOrEmpty(kontoFilter))
                query = query.Where(b => b.Konto == kontoFilter);

            if (brutto)
                return query.Sum(b => b.BruttoBetrag.InCent);
            else
                return (int)query.Sum(b => b.BruttoBetrag.NettoInCent);
        }

        // ----------------------------------------------
        // Sortierung
        // Reimplementiert: CEasyCashDoc::Sort()
        // ----------------------------------------------

        /// <summary>Sortiert alle Buchungen nach Datum, Uuid als Tiebreaker.</summary>
        public void Sort()
        {
            Buchungen.Sort((a, b) =>
            {
                int c = a.Datum.CompareTo(b.Datum);
                return c != 0 ? c : a.Uuid.CompareTo(b.Uuid);
            });
        }

        // ----------------------------------------------
        // AfA-Abgang (Anlagengegenstand ausscheiden)
        // ----------------------------------------------

        /// <summary>
        /// Schreibt eine Anlage aus dem Betriebsvermögen aus. Die laufende
        /// AfA-Buchung wird zu einer einfachen Ausgaben-Buchung über den
        /// aktuellen Restwert umgewandelt; die Original-Werte werden im
        /// Erweiterungs-Store unter "EasyCash" archiviert, damit das
        /// Anlagenverzeichnis sie in der Abgänge-Sektion noch zeigen kann.
        ///
        /// 1:1-Reimplementierung von CEasyCashView::AfAAbgang() (easycashview.cpp:7008).
        /// </summary>
        /// <param name="b">Die AfA-Buchung. Muss AfaJahre &gt; 1 haben.</param>
        /// <param name="restwertKonto">
        /// Name des Konto, auf das die Restwert-Ausgabe gebucht wird (z.B.
        /// das einer EUER-Feld-1135-Verknuepfung). Wird vom Aufrufer (Bridge)
        /// aus den Einstellungen ermittelt - die Engine selber kennt das
        /// Land-Setting und die Feld-Zuordnung nicht.
        /// </param>
        /// <returns>True wenn ausgeführt; false wenn b ungeeignet ist.</returns>
        public bool AfaAbgang(Buchung b, string restwertKonto)
        {
            if (b == null || b.AfaJahre <= 1)
                return false;

            // Originaldaten archivieren (genau wie SetErweiterungKey im
            // Native-Original; Datum und Betraege im Klartext, damit man
            // die Buchung notfalls von Hand wiederherstellen könnte).
            var anschDatum = new DateTime(
                b.Datum.Year - b.AfaNr + 1,
                b.Datum.Month,
                b.Datum.Day);

            b.Erweiterungen.Setze("EasyCash", "UrspruenglichesAnschaffungsdatum",
                anschDatum.ToString("d.M.yyyy"));
            b.Erweiterungen.Setze("EasyCash", "UrspruenglichesKonto",
                b.Konto ?? "");
            b.Erweiterungen.Setze("EasyCash", "UrspruenglicherBetrag",
                FormatCent(b.BruttoBetrag.InCent));
            b.Erweiterungen.Setze("EasyCash", "UrspruenglicherNettobetrag",
                FormatCent(b.BruttoBetrag.NettoInCent));
            b.Erweiterungen.Setze("EasyCash", "UrspruenglicheAbschreibungNr",
                b.AfaNr.ToString());
            b.Erweiterungen.Setze("EasyCash", "UrspruenglicheAbschreibungJahre",
                b.AfaJahre.ToString());
            b.Erweiterungen.Setze("EasyCash", "UrspruenglicherRestwert",
                FormatCent(b.AfaRestwertCent));
            b.Erweiterungen.Setze("EasyCash", "UrspruenglichesBestandskonto",
                b.Bestandskonto ?? "");

            // Buchung in eine einfache Ausgabe über den Restwert umwandeln
            b.Datum = new DateTime(Jahr, 1, 1);
            b.BruttoBetrag = Betrag.AusCent(b.AfaRestwertCent, 0); // ohne MWSt
            b.AfaRestwertCent = 0;
            b.AfaNr = 1;
            b.AfaJahre = 1;
            b.Konto = restwertKonto ?? "Restbuchwert abgegangener Anlagegüter";
            b.Bestandskonto = "kalkulatorische Restbuchwerte (bitte ignorieren)";

            InkrementBuchungszaehler();
            return true;
        }

        private static string FormatCent(long cent)
        {
            // Deutsches Waehrungsformat wie das Original-int_to_currency,
            // ohne Tausendertrenner, mit Komma als Dezimaltrennzeichen.
            long abs = cent < 0 ? -cent : cent;
            long whole = abs / 100;
            long fract = abs % 100;
            string sign = cent < 0 ? "-" : "";
            return $"{sign}{whole},{fract:D2}";
        }

        // ----------------------------------------------
        // Buchungszähler
        // ----------------------------------------------

        /// <summary>
        /// Inkrementiert den Buchungszähler und gibt den neuen Wert zurück.
        /// Reimplementiert CEasyCashDoc::InkrementBuchungszaehler().
        /// </summary>
        public int InkrementBuchungszaehler() => ++Buchungszaehler;

        // ----------------------------------------------
        // Laufende Belegnummern (Port aus buchendlg.cpp)
        //
        // Format wie v3: Buchstabe + vierstellige Zahl ("E0001", "A0042",
        // "B0007", "K0003"). E/A schlägt der Buchen-Dialog selbst vor (je
        // nach Buchungsart, nur wenn die Einstellung "laufende Belegnummern
        // erzeugen" an ist), B/K erscheinen, wenn man ein einzelnes "B"
        // bzw. "K" ins Belegfeld tippt (BuchenDlg::OnChangeBelegnummer).
        //
        // Hochgezählt wird NUR, wenn die vorgeschlagene Nummer tatsächlich
        // gebucht wurde -- also nicht, wenn der Anwender sie überschrieben
        // hat. Das ist dieselbe Regel wie in BuchenDlg::OnOK, aber nicht an
        // "neue Buchung" gebunden: v3 zählte bei "Kopieren mit neuer
        // Belegnummer" nicht weiter (Bedingung !m_ppb), die nächste Buchung
        // bekam dieselbe Nummer noch einmal.
        // ----------------------------------------------

        /// <summary>Belegnummer im v3-Format, z.B. ('A', 42) --> "A0042".</summary>
        public static string FormatiereBelegnummer(char praefix, int nummer) =>
            praefix + nummer.ToString("0000", System.Globalization.CultureInfo.InvariantCulture);

        /// <summary>
        /// Vorschlag für das Belegfeld einer neuen Buchung der Art -- oder ""
        /// wenn die Einstellung "laufende Belegnummern für Einnahmen bzw.
        /// Ausgaben erzeugen" aus ist (v3: leeres Feld).
        /// </summary>
        public string BelegnummerVorschlag(Buchungsart art)
        {
            if (art == Buchungsart.Ausgabe)
                return GlobaleEinstellungen.ErzeugeBelegnrAusgaben
                    ? FormatiereBelegnummer('A', LaufendeBelegnrAusgaben) : "";
            return GlobaleEinstellungen.ErzeugeBelegnrEinnahmen
                ? FormatiereBelegnummer('E', LaufendeBelegnrEinnahmen) : "";
        }

        /// <summary>
        /// Kurzwahl im Belegfeld: ein einzelnes "B"/"b" bzw. "K"/"k" wird zur
        /// nächsten Bank- bzw. Kassen-Belegnummer, sofern deren Einstellung an
        /// ist. Sonst null (Eingabe bleibt, wie sie ist).
        /// </summary>
        public string BelegnummerKurzwahl(string eingabe)
        {
            if (eingabe == null || eingabe.Length != 1) return null;
            switch (char.ToUpperInvariant(eingabe[0]))
            {
                case 'B':
                    return GlobaleEinstellungen.ErzeugeBelegnrBank
                        ? FormatiereBelegnummer('B', LaufendeBelegnrBank) : null;
                case 'K':
                    return GlobaleEinstellungen.ErzeugeBelegnrKasse
                        ? FormatiereBelegnummer('K', LaufendeBelegnrKasse) : null;
                default:
                    return null;
            }
        }

        /// <summary>
        /// Zählt die laufenden Belegnummern weiter, deren aktuelle Nummer in
        /// den gebuchten Buchungen vorkommt (jeder Zähler höchstens einmal).
        /// E nur in Einnahmen, A nur in Ausgaben, B/K in beiden; immer nur bei
        /// eingeschalteter Einstellung. "Vorkommen" heißt: gleich, oder als
        /// Anfang/Teil mit Nicht-Ziffer danach -- ein Beleg-Template der
        /// Vorlage wie "$beleg/1" macht daraus "A0042/1", die Nummer ist
        /// trotzdem vergeben; "A00421" dagegen ist eine andere Nummer.
        /// </summary>
        /// <returns>true, wenn mindestens ein Zähler erhöht wurde.</returns>
        public bool VermerkeVergebeneBelegnummern(IEnumerable<Buchung> gebucht)
        {
            if (gebucht == null) return false;
            var liste = gebucht.Where(b => b != null).ToList();

            bool Vergeben(char praefix, int nummer, Buchungsart? nurArt)
            {
                string nr = FormatiereBelegnummer(praefix, nummer);
                return liste.Any(b => (nurArt == null || b.Art == nurArt)
                                      && EnthaeltBelegnummer(b.Belegnummer, nr));
            }

            bool geaendert = false;
            if (GlobaleEinstellungen.ErzeugeBelegnrEinnahmen
                && Vergeben('E', LaufendeBelegnrEinnahmen, Buchungsart.Einnahme))
            { LaufendeBelegnrEinnahmen++; geaendert = true; }
            if (GlobaleEinstellungen.ErzeugeBelegnrAusgaben
                && Vergeben('A', LaufendeBelegnrAusgaben, Buchungsart.Ausgabe))
            { LaufendeBelegnrAusgaben++; geaendert = true; }
            if (GlobaleEinstellungen.ErzeugeBelegnrBank
                && Vergeben('B', LaufendeBelegnrBank, null))
            { LaufendeBelegnrBank++; geaendert = true; }
            if (GlobaleEinstellungen.ErzeugeBelegnrKasse
                && Vergeben('K', LaufendeBelegnrKasse, null))
            { LaufendeBelegnrKasse++; geaendert = true; }
            return geaendert;
        }

        /// <summary>Kommt <paramref name="nummer"/> in <paramref name="beleg"/>
        /// vor, ohne dass direkt danach eine Ziffer folgt?</summary>
        public static bool EnthaeltBelegnummer(string beleg, string nummer)
        {
            if (string.IsNullOrEmpty(beleg) || string.IsNullOrEmpty(nummer)) return false;
            int start = 0;
            while (true)
            {
                int i = beleg.IndexOf(nummer, start, StringComparison.OrdinalIgnoreCase);
                if (i < 0) return false;
                int ende = i + nummer.Length;
                bool linksFrei = i == 0 || !char.IsLetterOrDigit(beleg[i - 1]);
                if (linksFrei && (ende >= beleg.Length || !char.IsDigit(beleg[ende])))
                    return true;
                start = i + 1;
            }
        }

        // ----------------------------------------------
        // Dauerbuchungen ausführen
        // ----------------------------------------------

        /// <summary>
        /// Führt alle fälligen Dauerbuchungen bis zum Stichtag aus.
        /// Gibt die neu erzeugten Buchungen zurück.
        /// </summary>
        public List<Buchung> FuehreDauerbuchungenAus(DateTime stichtag)
        {
            var neueBuchungen = new List<Buchung>();

            foreach (var db in Dauerbuchungen)
            {
                foreach (var termin in db.FaelligeTermine(stichtag))
                {
                    var buchung = db.ErzeugeBuchung(termin);
                    Buchungen.Add(buchung);
                    neueBuchungen.Add(buchung);

                    // Belegnummer-Auto-Inkrement
                    if (buchung.Art == Buchungsart.Einnahme)
                        LaufendeBelegnrEinnahmen++;
                    else
                        LaufendeBelegnrAusgaben++;
                }

                // AusgefuehrtBis aktualisieren
                if (neueBuchungen.Count > 0)
                    db.AusgefuehrtBis = stichtag;
            }

            Sort();
            return neueBuchungen;
        }

        /// <summary>
        /// Prüft, ob alle Dauerbuchungen bis Jahresende ausgeführt wurden.
        /// Gibt Warnungen für nicht vollständig ausgeführte Dauerbuchungen zurück.
        /// </summary>
        public List<string> PruefeDauerbuchungenVollstaendig()
        {
            var warnungen = new List<string>();
            var jahresende = new DateTime(Jahr, 12, 31);

            foreach (var db in Dauerbuchungen)
            {
                if (db.AusgefuehrtBis < jahresende && db.BisDatum >= jahresende)
                {
                    warnungen.Add($"Dauerbuchung '{db.Beschreibung}' wurde noch nicht " +
                                  $"bis zum Jahresende ausgeführt (zuletzt: {db.AusgefuehrtBis:d}).");
                }
            }

            return warnungen;
        }

        // ----------------------------------------------
        // Jahreswechsel
        // Reimplementiert: CEasyCashDoc::Jahreswechsel()
        // ----------------------------------------------

        /// <summary>
        /// Erstellt ein neues Dokument für das Folgejahr.
        /// Übernimmt AfA-Buchungen mit fortgesetzter Abschreibung
        /// und kopiert alle Dauerbuchungen.
        /// Reimplementiert CEasyCashDoc::Jahreswechsel().
        /// </summary>
        public BuchungsDocument Jahreswechsel()
        {
            var neuesDoc = new BuchungsDocument
            {
                Jahr = Jahr + 1,
                Buchungszaehler = Buchungszaehler,
                Waehrung = Waehrung,
                UrspruenglicheWaehrung = UrspruenglicheWaehrung,
                GlobaleAfaGenauigkeit = GlobaleAfaGenauigkeit,
                Erweiterungen = Erweiterungen.Clone(),
                LaufendeBelegnrEinnahmen = 1,
                LaufendeBelegnrAusgaben = 1,
                LaufendeBelegnrBank = 1,
                LaufendeBelegnrKasse = 1
            };

            string slashAltesJahr = $"/{Jahr:D4}";

            // AfA-Ausgaben ins neue Jahr übernehmen
            foreach (var b in Ausgaben)
            {
                if (b.AfaJahre <= 1) continue;

                long afaBetragDiesesJahr = AfaCalculator.GetBuchungsjahrNetto(b, GlobaleAfaGenauigkeit);
                if (b.AfaRestwertCent <= afaBetragDiesesJahr) continue;

                var kopie = b.Clone();
                kopie.Art = Buchungsart.Ausgabe;

                // Belegnummer mit Jahreskennung erweitern
                if (!string.IsNullOrEmpty(kopie.Belegnummer) &&
                    !kopie.Belegnummer.Contains("/20"))
                {
                    kopie.Belegnummer += slashAltesJahr;
                }

                // Restwert und Nummer fortschreiben
                kopie.AfaRestwertCent -= (int)afaBetragDiesesJahr;
                kopie.AfaNr++;

                // Datum ins neue Jahr setzen
                kopie.Datum = new DateTime(
                    kopie.Datum.Year + 1,
                    kopie.Datum.Month,
                    kopie.Datum.Day);

                // Degressive AfA: prüfen ob Wechsel auf linear sinnvoll
                if (kopie.AfaDegressiv && !(kopie.AfaSatz == 75 &&
                    kopie.AfaGenauigkeit == AfaGenauigkeit.Ganzjahr))
                {
                    long rateDegressiv = AfaCalculator.GetBuchungsjahrNetto(
                        kopie, GlobaleAfaGenauigkeit);

                    kopie.AfaDegressiv = false; // temporär für Test
                    long rateLinear = AfaCalculator.GetBuchungsjahrNetto(
                        kopie, GlobaleAfaGenauigkeit);

                    // Nur zurück auf degressiv, wenn degressiv noch höher
                    if (rateDegressiv >= rateLinear)
                        kopie.AfaDegressiv = true;
                    // sonst bleibt linear (automatischer Wechsel)
                }

                neuesDoc.Buchungen.Add(kopie);
            }

            // Alle Dauerbuchungen komplett übernehmen
            foreach (var db in Dauerbuchungen)
            {
                neuesDoc.Dauerbuchungen.Add(db.Clone());
            }

            return neuesDoc;
        }

        // ----------------------------------------------
        // Hilfsmethoden
        // ----------------------------------------------

        /// <summary>
        /// Übernimmt Buchungen, Dauerbuchungen und alle Dokumentfelder aus
        /// einem anderen Dokument (z.B. frisch aus dem XML-Format gelesen) in
        /// DIESES Objekt. Gebraucht, wo die Identität des Dokuments bestehen
        /// bleiben muss -- die Bridge hält die Engine-Instanz fest. Die
        /// Kontenlisten (aus der ini) bleiben unberührt.
        /// </summary>
        public void UebernimmVon(BuchungsDocument quelle)
        {
            if (quelle == null) throw new ArgumentNullException(nameof(quelle));
            Buchungen.Clear();
            Buchungen.AddRange(quelle.Buchungen);
            Dauerbuchungen.Clear();
            Dauerbuchungen.AddRange(quelle.Dauerbuchungen);
            Buchungszaehler = quelle.Buchungszaehler;
            LaufendeBelegnrEinnahmen = quelle.LaufendeBelegnrEinnahmen;
            LaufendeBelegnrAusgaben = quelle.LaufendeBelegnrAusgaben;
            LaufendeBelegnrBank = quelle.LaufendeBelegnrBank;
            LaufendeBelegnrKasse = quelle.LaufendeBelegnrKasse;
            Jahr = quelle.Jahr;
            Waehrung = quelle.Waehrung;
            UrspruenglicheWaehrung = quelle.UrspruenglicheWaehrung;
            GlobaleAfaGenauigkeit = quelle.GlobaleAfaGenauigkeit;
            DokumentVersion = quelle.DokumentVersion;
            BackupNachfrageIntervallTage = quelle.BackupNachfrageIntervallTage;
            BackupNachfrageTermin = quelle.BackupNachfrageTermin;
            Erweiterungen = quelle.Erweiterungen.Clone();
            Sort();
        }

        /// <summary>
        /// Prüft ob eine Buchung zu den Einnahmen gehört.
        /// Reimplementiert CEasyCashDoc::BuchungIstEinnahme().
        /// Im Original: lineare Suche durch die Einnahmen-Linked-List.
        /// </summary>
        public bool BuchungIstEinnahme(Buchung b) =>
            b.Art == Buchungsart.Einnahme;

        /// <summary>
        /// Prüft ob eine Buchung zu den Ausgaben gehört.
        /// Reimplementiert CEasyCashDoc::BuchungIstAusgabe().
        /// </summary>
        public bool BuchungIstAusgabe(Buchung b) =>
            b.Art == Buchungsart.Ausgabe;
    }
}
